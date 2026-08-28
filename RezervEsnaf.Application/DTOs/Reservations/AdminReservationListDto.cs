using RezervEsnaf.Domain.Enums;

namespace RezervEsnaf.Application.DTOs.Reservations;

public class AdminReservationListDto
{
    public int Id { get; set; }

    public string ReservationCode { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public string CustomerEmail { get; set; } = string.Empty;

    public string? CustomerPhoneNumber { get; set; }

    public DateTime CheckInDate { get; set; }

    public DateTime CheckOutDate { get; set; }

    public int GuestCount { get; set; }

    public int NightCount { get; set; }

    public decimal TotalPrice { get; set; }

    public ReservationStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public IReadOnlyList<MyReservationRoomDto> Rooms { get; set; } = [];
}
