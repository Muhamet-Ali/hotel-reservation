namespace RezervEsnaf.Application.DTOs.Payments;

public sealed class PaymentReservationSummaryDto
{
    public int ReservationId { get; init; }
    public string ReservationCode { get; init; } = string.Empty;
    public DateTime CheckInDate { get; init; }
    public DateTime CheckOutDate { get; init; }
    public decimal TotalPrice { get; init; }
    public IReadOnlyList<string> Rooms { get; init; } = [];
}
