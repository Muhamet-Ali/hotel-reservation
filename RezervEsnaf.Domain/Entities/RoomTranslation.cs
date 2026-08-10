namespace RezervEsnaf.Domain.Entities;

public class RoomTranslation : BaseEntity
{
    public int RoomId { get; set; }

    public string CultureCode { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public Room Room { get; set; } = null!;
}
