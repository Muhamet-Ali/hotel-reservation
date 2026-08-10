using RezervEsnaf.Domain.Enums;

namespace RezervEsnaf.Application.DTOs.Reservations;

public class ReservationCreatedDto
{
    public int ReservationId { get; set; }

    public string ReservationCode { get; set; } = string.Empty;

    public int RoomId { get; set; }

    public string RoomName { get; set; } = string.Empty;

    public DateTime CheckInDate { get; set; }

    public DateTime CheckOutDate { get; set; }

    public int NightCount { get; set; }

    public decimal PricePerNight { get; set; }

    public decimal TotalPrice { get; set; }

    public ReservationStatus Status { get; set; }
}
