namespace Frame4.Services;

public class CompensationService : ICompensationService
{
    private readonly ILogger<CompensationService> _logger;

    public CompensationService(ILogger<CompensationService> logger)
    {
        _logger = logger;
    }

    public Task CancelReservationAsync(string processKey, string correlationId)
    {
        _logger.LogInformation(
            "Компенсация: отмена бронирования для процесса {ProcessKey}, corr={CorrelationId}",
            processKey, correlationId);
        return Task.CompletedTask;
    }
}