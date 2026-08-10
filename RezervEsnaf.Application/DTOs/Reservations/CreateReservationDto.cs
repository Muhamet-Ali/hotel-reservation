using System.ComponentModel.DataAnnotations;

namespace RezervEsnaf.Application.DTOs.Reservations;

public class CreateReservationDto : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "A valid room must be selected.")]
    public int RoomId { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Check-in date")]
    public DateTime CheckInDate { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Check-out date")]
    public DateTime CheckOutDate { get; set; }

    [Range(1, 10, ErrorMessage = "Guest count must be between 1 and 10.")]
    [Display(Name = "Guests")]
    public int GuestCount { get; set; } = 1;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (CheckInDate.Date < DateTime.Today)
        {
            yield return new ValidationResult(
                "Check-in date cannot be earlier than today.",
                [nameof(CheckInDate)]);
        }

        if (CheckOutDate.Date <= CheckInDate.Date)
        {
            yield return new ValidationResult(
                "Check-out date must be later than the check-in date.",
                [nameof(CheckOutDate)]);
        }
    }
}
