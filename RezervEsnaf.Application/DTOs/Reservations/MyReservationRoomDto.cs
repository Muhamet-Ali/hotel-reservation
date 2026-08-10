namespace RezervEsnaf.Application.DTOs.Reservations;

public class MyReservationRoomDto
{
    public string RoomName { get; set; } = string.Empty;

    public string RoomNumber { get; set; } = string.Empty;

    public string RoomTypeName { get; set; } = string.Empty;

    public decimal PricePerNight { get; set; }
}
