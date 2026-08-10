namespace RezervEsnaf.Application.DTOs.Rooms;

public class UpdateRoomImageDto
{
    public int Id { get; set; }

    public string ImageName { get; set; } = string.Empty;

    public string? NewImageName { get; set; }
}
