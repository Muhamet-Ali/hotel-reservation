using RezervEsnaf.Domain.Enums;

namespace RezervEsnaf.Domain.Entities;

public class Payment : BaseEntity
{
    public int ReservationId { get; set; }

    public decimal Amount { get; set; }

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public string TransactionNumber { get; set; } = string.Empty;

    public string Token { get; set; } = string.Empty;

    public string ConversationId { get; set; } = string.Empty;

    public DateTime PaymentDate { get; set; }

    public Reservations Reservation { get; set; } = null!;
}
