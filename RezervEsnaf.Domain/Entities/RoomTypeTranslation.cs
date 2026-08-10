namespace RezervEsnaf.Domain.Entities;

public class RoomTypeTranslation : BaseEntity
{
    public int RoomTypeId { get; set; }

    public string CultureCode { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public RoomType RoomType { get; set; } = null!;
}
