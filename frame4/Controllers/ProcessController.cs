using Frame4.Services;
using Microsoft.AspNetCore.Mvc;

namespace Frame4.Controllers;

[ApiController]
[Route("api/process/{processKey}")]
public class ProcessController : ControllerBase
{
    private readonly IProcessService _processService;
    private readonly ILogger<ProcessController> _logger;

    public ProcessController(IProcessService processService, ILogger<ProcessController> logger)
    {
        _processService = processService;
        _logger = logger;
    }

    private string GetCorrelationId() =>
        HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");

    [HttpPost("accept")]
    public async Task<IActionResult> Accept(
        [FromRoute] string processKey,
        [FromQuery] string idempotencyKey)
    {
        var correlationId = GetCorrelationId();
        _logger.LogInformation("Запрос Accept, processKey={ProcessKey}, idempotencyKey={IdempotencyKey}, corr={CorrelationId}",
            processKey, idempotencyKey, correlationId);
        var newState = await _processService.AcceptAsync(processKey, idempotencyKey, correlationId);
        return Ok(new { processKey, state = newState.ToString(), correlationId });
    }

    [HttpPost("reserve")]
    public async Task<IActionResult> Reserve(
        [FromRoute] string processKey,
        [FromQuery] string idempotencyKey)
    {
        var correlationId = GetCorrelationId();
        var newState = await _processService.ReserveAsync(processKey, idempotencyKey, correlationId);
        return Ok(new { processKey, state = newState.ToString(), correlationId });
    }

    [HttpPost("grant-access")]
    public async Task<IActionResult> GrantAccess(
        [FromRoute] string processKey,
        [FromQuery] string idempotencyKey)
    {
        var correlationId = GetCorrelationId();
        var newState = await _processService.GrantAccessAsync(processKey, idempotencyKey, correlationId);
        return Ok(new { processKey, state = newState.ToString(), correlationId });
    }

    [HttpPost("complete")]
    public async Task<IActionResult> Complete(
        [FromRoute] string processKey,
        [FromQuery] string idempotencyKey)
    {
        var correlationId = GetCorrelationId();
        var newState = await _processService.CompleteAsync(processKey, idempotencyKey, correlationId);
        return Ok(new { processKey, state = newState.ToString(), correlationId });
    }
}