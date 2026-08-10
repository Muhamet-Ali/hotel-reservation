namespace RezervEsnaf.Application.DTOs.Rooms;

public class RoomsByTypeDto
{
    public int RoomTypeId { get; set; }

    public string RoomTypeName { get; set; } = string.Empty;

    public IReadOnlyList<RoomListDto> Rooms { get; set; } = [];
}
