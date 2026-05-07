using Frame4.Models;

namespace Frame4.Services;

public interface IProcessService
{
    Task<ProcessState> AcceptAsync(string processKey, string idempotencyKey, string correlationId);
    Task<ProcessState> ReserveAsync(string processKey, string idempotencyKey, string correlationId);
    Task<ProcessState> GrantAccessAsync(string processKey, string idempotencyKey, string correlationId);
    Task<ProcessState> CompleteAsync(string processKey, string idempotencyKey, string correlationId);
}