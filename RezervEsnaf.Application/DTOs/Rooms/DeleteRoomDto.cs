namespace RezervEsnaf.Application.DTOs.Rooms;

public class DeleteRoomDto
{
    public int Id { get; set; }

    public string RoomNumber { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string RoomTypeName { get; set; } = string.Empty;

    public IReadOnlyList<string> ImageNames { get; set; }
        = Array.Empty<string>();
}
