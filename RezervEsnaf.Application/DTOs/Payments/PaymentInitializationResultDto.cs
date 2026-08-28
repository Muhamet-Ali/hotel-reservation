namespace RezervEsnaf.Application.DTOs.Payments;

public sealed class PaymentInitializationResultDto
{
    public bool IsSuccess { get; init; }
    public string? Token { get; init; }
    public string? CheckoutFormContent { get; init; }
    public string? ErrorMessage { get; init; }
    public PaymentReservationSummaryDto? Reservation { get; init; }
}
