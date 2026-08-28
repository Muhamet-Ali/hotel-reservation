using RezervEsnaf.Application.DTOs.Reservations;

namespace RezervEsnaf.Areas.SuperAdmin.Models;

public class AdminReservationsViewModel
{
    public AdminReservationFilterDto Filter { get; set; } = new();

    public IReadOnlyList<AdminReservationListDto> Reservations { get; set; } = [];
}
