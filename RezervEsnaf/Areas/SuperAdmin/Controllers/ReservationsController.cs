using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RezervEsnaf.Application.DTOs.Reservations;
using RezervEsnaf.Application.Interfaces.Services;
using RezervEsnaf.Areas.SuperAdmin.Models;
using RezervEsnaf.Domain.Constants;

namespace RezervEsnaf.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = AppRoles.SuperAdmin)]
public class ReservationsController : Controller
{
    private readonly IReservationService _reservationService;

    public ReservationsController(IReservationService reservationService)
    {
        _reservationService = reservationService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        AdminReservationFilterDto filter,
        CancellationToken cancellationToken)
    {
        var model = new AdminReservationsViewModel { Filter = filter };

        if (ModelState.IsValid)
        {
            model.Reservations = await _reservationService.GetAllForAdminAsync(
                filter,
                cancellationToken);
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(
        int id,
        CancellationToken cancellationToken)
    {
        var succeeded = await _reservationService.CancelReservationForAdminAsync(
            id,
            cancellationToken);

        TempData[succeeded ? "SuccessMessage" : "ErrorMessage"] =
            succeeded
                ? "Rezervasyon başarıyla iptal edildi."
                : "Rezervasyon iptal edilemedi. Kayıt iptal edilmiş veya check-in tarihi geçmiş olabilir.";

        return RedirectToAction(nameof(Index));
    }
}
