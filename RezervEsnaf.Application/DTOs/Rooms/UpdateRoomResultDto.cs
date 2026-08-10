namespace RezervEsnaf.Application.DTOs.Rooms;

public class UpdateRoomResultDto
{
    public bool Succeeded { get; set; }

    public string? ErrorMessage { get; set; }

    public IReadOnlyList<string> ReplacedImageNames { get; set; }
        = Array.Empty<string>();
}
