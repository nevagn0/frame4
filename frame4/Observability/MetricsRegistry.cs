using Prometheus;

namespace Frame4.Observability;

public static class MetricsRegistry
{
    public static readonly Counter SuccessfulTransitionsCounter = Metrics
        .CreateCounter("frame4_process_transitions_success_total",
            "Total successful state transitions",
            new CounterConfiguration { LabelNames = new[] { "step" } });

    public static readonly Counter ErrorTransitionsCounter = Metrics
        .CreateCounter("frame4_process_transitions_errors_total",
            "Total failed transitions");

    public static readonly Counter RepeatedDeliveriesCounter = Metrics
        .CreateCounter("frame4_process_repeated_deliveries_total",
            "Total repeated (idempotent) deliveries");

    public static readonly Counter CompensationsCounter = Metrics
        .CreateCounter("frame4_process_compensations_total",
            "Total compensations performed");

    public static readonly Histogram StepLatencyHistogram = Metrics
        .CreateHistogram("frame4_process_step_latency_seconds",
            "Latency of step execution in seconds",
            new HistogramConfiguration { LabelNames = new[] { "step" } });
}