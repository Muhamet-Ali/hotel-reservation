using System.ComponentModel.DataAnnotations;

namespace RezervEsnaf.Application.DTOs.RoomTypes;

public class CreateRoomTypeDto
{
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string ImageName { get; set; } = string.Empty;
}
