using Frame4.Observability;
using Frame4.Services;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Prometheus;
using Scalar.AspNetCore;
using System.Collections.Concurrent;
using Process = Frame4.Models.Process; // псевдоним

var builder = WebApplication.CreateBuilder(args);

// === Сервисы ===
builder.Services.AddControllers();
builder.Services.AddSingleton<ConcurrentDictionary<string, Process>>();
builder.Services.AddSingleton<IProcessService, ProcessService>();
builder.Services.AddSingleton<ICompensationService, CompensationService>();

// === OpenAPI (генерация спецификации) ===
builder.Services.AddOpenApi();

// === Health Checks ===
builder.Services.AddHealthChecks()
    .AddCheck("critical_degradation", () =>
    {
        bool degraded = MetricsRegistry.ErrorTransitionsCounter.Value > 5;
        return degraded
            ? HealthCheckResult.Unhealthy("Слишком много ошибок переходов")
            : HealthCheckResult.Healthy();
    });

var app = builder.Build();

// === Middleware ===
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseRouting();
app.UseHttpMetrics();   // Prometheus метрики HTTP

// === OpenAPI (маппинг) ===
app.MapOpenApi();       // эндпоинт /openapi/v1.json

// === Маршруты ===
app.MapControllers();
app.MapMetrics();       // /metrics

// === Health Checks ===
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false // liveness – всегда жив
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Name == "critical_degradation"
});

// === Scalar UI ===
app.MapScalarApiReference(options =>
{
    options.WithTitle("Frame4 API")
           .WithTheme(ScalarTheme.DeepSpace)   // тёмная тема
           .WithDarkModeToggle(true)           // кнопка переключения на светлую
           .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
});

app.Run();