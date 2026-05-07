using Frame4.Models;
using Frame4.Observability;
using Frame4.StateMachine;
using System.Collections.Concurrent;
// Разрешаем конфликт с System.Diagnostics.Process
using Process = Frame4.Models.Process;

namespace Frame4.Services;

public class ProcessService : IProcessService
{
    private readonly ConcurrentDictionary<string, Process> _processes;
    private readonly ICompensationService _compensation;
    private readonly ILogger<ProcessService> _logger;
    private static readonly Random Rnd = new();

    public ProcessService(
        ConcurrentDictionary<string, Process> processes,
        ICompensationService compensation,
        ILogger<ProcessService> logger)
    {
        _processes = processes;
        _compensation = compensation;
        _logger = logger;
    }

    public Task<ProcessState> AcceptAsync(string processKey, string idempotencyKey, string correlationId)
        => ExecuteStepAsync(processKey, idempotencyKey, correlationId, ProcessStep.Accept,
            () => Task.CompletedTask);

    public Task<ProcessState> ReserveAsync(string processKey, string idempotencyKey, string correlationId)
        => ExecuteStepAsync(processKey, idempotencyKey, correlationId, ProcessStep.Reserve,
            () => Task.CompletedTask);

    public Task<ProcessState> GrantAccessAsync(string processKey, string idempotencyKey, string correlationId)
        => ExecuteStepAsync(processKey, idempotencyKey, correlationId, ProcessStep.GrantAccess,
            () => _compensation.CancelReservationAsync(processKey, correlationId));

    public Task<ProcessState> CompleteAsync(string processKey, string idempotencyKey, string correlationId)
        => ExecuteStepAsync(processKey, idempotencyKey, correlationId, ProcessStep.Complete,
            () => Task.CompletedTask);

    private async Task<ProcessState> ExecuteStepAsync(
        string processKey,
        string idempotencyKey,
        string correlationId,
        ProcessStep step,
        Func<Task> compensationAction)
    {
        Process process = _processes.GetOrAdd(processKey, k => new Process(k));

        lock (process)
        {
            if (process.ProcessedEvents.Contains(idempotencyKey))
            {
                _logger.LogWarning(
                    "Повтор события с ключом {IdempotencyKey} для процесса {ProcessKey}, corr={CorrelationId}",
                    idempotencyKey, processKey, correlationId);
                MetricsRegistry.RepeatedDeliveriesCounter.Inc();
                return process.CurrentState;
            }

            if (!ProcessStateMachine.TryGetNextState(process.CurrentState, step, out ProcessState nextState))
                throw new InvalidOperationException(
                    $"Недопустимый шаг {step}. Текущее состояние: {process.CurrentState}");

            var previousState = process.CurrentState;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                if (step == ProcessStep.GrantAccess && Rnd.NextDouble() < 0.3)
                    throw new Exception("Сбой выдачи доступа");

                process.CurrentState = nextState;
                process.ProcessedEvents.Add(idempotencyKey);
                sw.Stop();

                _logger.LogInformation(
                    "Переход {Step} выполнен успешно. Процесс {ProcessKey}: {OldState} -> {NewState}, corr={CorrelationId}, задержка={Elapsed}ms",
                    step, processKey, previousState, nextState, correlationId, sw.ElapsedMilliseconds);

                MetricsRegistry.SuccessfulTransitionsCounter.WithLabels(step.ToString()).Inc();
            }
            catch (Exception ex) when (step == ProcessStep.GrantAccess)
            {
                sw.Stop();
                _logger.LogError(ex,
                    "Сбой шага GrantAccess для процесса {ProcessKey}, corr={CorrelationId}. Запуск компенсации.",
                    processKey, correlationId);
                MetricsRegistry.ErrorTransitionsCounter.Inc();

                compensationAction().GetAwaiter().GetResult();

                process.CurrentState = ProcessState.CompensationDone;
                process.ProcessedEvents.Add(idempotencyKey);

                _logger.LogInformation(
                    "Компенсация выполнена. Процесс {ProcessKey} переведён в {NewState}, corr={CorrelationId}",
                    processKey, process.CurrentState, correlationId);
                MetricsRegistry.CompensationsCounter.Inc();
                MetricsRegistry.ErrorTransitionsCounter.Inc();
                MetricsRegistry.StepLatencyHistogram.WithLabels(step.ToString()).Observe(sw.Elapsed.TotalSeconds);
            }
            catch (Exception ex)
            {
                sw.Stop();
                _logger.LogError(ex,
                    "Сбой шага {Step} для процесса {ProcessKey}, corr={CorrelationId}",
                    step, processKey, correlationId);
                MetricsRegistry.ErrorTransitionsCounter.Inc();
                process.CurrentState = ProcessState.Error;
                process.ProcessedEvents.Add(idempotencyKey);
                MetricsRegistry.StepLatencyHistogram.WithLabels(step.ToString()).Observe(sw.Elapsed.TotalSeconds);
            }
        }
        return process.CurrentState;
    }
}