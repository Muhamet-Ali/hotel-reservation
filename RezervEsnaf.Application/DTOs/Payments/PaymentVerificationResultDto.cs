namespace RezervEsnaf.Application.DTOs.Payments;

public sealed class PaymentVerificationResultDto
{
    public bool IsSuccess { get; init; }
    public int? ReservationId { get; init; }
    public string? ReservationCode { get; init; }
    public string? ErrorMessage { get; init; }
}
