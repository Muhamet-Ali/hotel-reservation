namespace RezervEsnaf.Application.DTOs.Rooms;

public class AdminRoomListDto
{
    public int Id { get; set; }

    public string RoomNumber { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string RoomTypeName { get; set; } = string.Empty;

    public int BedCount { get; set; }

    public decimal? OldPrice { get; set; }

    public decimal NewPrice { get; set; }

    public DateTime CreatedAt { get; set; }
}
