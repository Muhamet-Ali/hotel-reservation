using System.ComponentModel.DataAnnotations;
using RezervEsnaf.Domain.Enums;

namespace RezervEsnaf.Application.DTOs.Reservations;

public class AdminReservationFilterDto : IValidatableObject
{
    [StringLength(100)]
    public string? SearchTerm { get; set; }

    [StringLength(20)]
    public string? RoomNumber { get; set; }

    public ReservationStatus? Status { get; set; }

    public DateTime? CheckInFrom { get; set; }

    public DateTime? CheckInTo { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CheckInFrom.HasValue
            && CheckInTo.HasValue
            && CheckInTo.Value.Date < CheckInFrom.Value.Date)
        {
            yield return new ValidationResult(
                "Giriş bitiş tarihi başlangıç tarihinden önce olamaz.",
                [nameof(CheckInTo)]);
        }
    }
}
