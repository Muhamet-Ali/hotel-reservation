using System.ComponentModel.DataAnnotations;

namespace RezervEsnaf.Application.DTOs.Rooms;

public class UpdateRoomDto
{
    [Range(1, int.MaxValue, ErrorMessage = "A valid room must be selected.")]
    public int Id { get; set; }

    [Required(ErrorMessage = "Room number is required.")]
    [StringLength(20, ErrorMessage = "Room number can contain at most 20 characters.")]
    [Display(Name = "Room number")]
    public string RoomNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Room name is required.")]
    [StringLength(100, ErrorMessage = "Room name can contain at most 100 characters.")]
    [Display(Name = "Room name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(1000, ErrorMessage = "Description can contain at most 1000 characters.")]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [Range(1, 20, ErrorMessage = "Bed count must be between 1 and 20.")]
    [Display(Name = "Bed count")]
    public int BedCount { get; set; }

    [Range(
        typeof(decimal),
        "0",
        "9999999",
        ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Old price is invalid.")]
    [Display(Name = "Old price")]
    public decimal? OldPrice { get; set; }

    [Range(
        typeof(decimal),
        "0.01",
        "9999999",
        ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Current price must be greater than zero.")]
    [Display(Name = "Current price")]
    public decimal NewPrice { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select a room type.")]
    [Display(Name = "Room type")]
    public int RoomTypeId { get; set; }

    public IReadOnlyList<UpdateRoomImageDto> Images { get; set; }
        = Array.Empty<UpdateRoomImageDto>();
}
