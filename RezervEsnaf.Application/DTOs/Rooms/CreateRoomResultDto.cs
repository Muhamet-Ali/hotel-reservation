namespace RezervEsnaf.Application.DTOs.Rooms;

public class CreateRoomResultDto
{
    public bool Succeeded { get; set; }

    public int? RoomId { get; set; }

    public string? ErrorMessage { get; set; }
}
