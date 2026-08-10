namespace RezervEsnaf.Application.DTOs.Rooms;

public class DeleteRoomResultDto
{
    public bool Succeeded { get; set; }

    public string? ErrorMessage { get; set; }

    public IReadOnlyList<string> DeletedImageNames { get; set; }
        = Array.Empty<string>();
}
