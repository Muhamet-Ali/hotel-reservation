using RezervEsnaf.Domain.Enums;

namespace RezervEsnaf.Application.DTOs.Reservations;

public class MyReservationListDto
{
    public int Id { get; set; }

    public string ReservationCode { get; set; } = string.Empty;

    public DateTime CheckInDate { get; set; }

    public DateTime CheckOutDate { get; set; }

    public int NightCount { get; set; }

    public decimal TotalPrice { get; set; }

    public ReservationStatus Status { get; set; }

    public DateTime? PaymentExpiresAt { get; set; }

    public IReadOnlyList<MyReservationRoomDto> Rooms { get; set; } = [];
}
