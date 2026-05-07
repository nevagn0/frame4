namespace Frame4.Services;

public interface ICompensationService
{
    Task CancelReservationAsync(string processKey, string correlationId);
}