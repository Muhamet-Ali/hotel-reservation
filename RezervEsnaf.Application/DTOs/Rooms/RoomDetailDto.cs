namespace RezervEsnaf.Application.DTOs.Rooms;

public class RoomDetailDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string RoomNumber { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int BedCount { get; set; }

    public int RoomTypeId { get; set; }

    public string RoomTypeName { get; set; } = string.Empty;

    public decimal? OldPrice { get; set; }

    public decimal NewPrice { get; set; }

    public IReadOnlyList<RoomImageDto> Images { get; set; } = [];
}
