using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using RezervEsnaf.Application.DTOs.Reservations;
using RezervEsnaf.Application.Interfaces.Services;
using RezervEsnaf.Application.Interfaces.Payments;
using RezervEsnaf.Localization;

namespace RezervEsnaf.Controllers;

[Authorize]
public class ReservationsController : Controller
{
    private readonly IReservationService _reservationService;
    private readonly IStringLocalizer<SharedResource> _localizer;
    private readonly IPaymentGateway _paymentGateway;

    public ReservationsController(
        IReservationService reservationService,
        IStringLocalizer<SharedResource> localizer,
        IPaymentGateway paymentGateway)
    {
        _reservationService = reservationService;
        _localizer = localizer;
        _paymentGateway = paymentGateway;
    }

    [HttpGet]
    public async Task<IActionResult> MyReservations(
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var reservations = await _reservationService.GetByUserIdAsync(
            userId,
            cancellationToken);

        return View(reservations);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateReservationDto request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["ReservationError"] =
                _localizer["CheckReservationDetails"].Value;

            return RedirectToAction(
                "Detail",
                "Rooms",
                new
                {
                    id = request.RoomId,
                    checkInDate = request.CheckInDate.ToString("yyyy-MM-dd"),
                    checkOutDate = request.CheckOutDate.ToString("yyyy-MM-dd")
                });
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await _reservationService.CreateAsync(
            userId,
            request,
            cancellationToken);

        if (result is null)
        {
            TempData["ReservationError"] =
                _localizer["RoomNoLongerAvailable"].Value;

            return RedirectToAction(
                "Detail",
                "Rooms",
                new
                {
                    id = request.RoomId,
                    checkInDate = request.CheckInDate.ToString("yyyy-MM-dd"),
                    checkOutDate = request.CheckOutDate.ToString("yyyy-MM-dd")
                });
        }

        var callbackUrl = Url.Action(
            "Callback",
            "Payment",
            values: null,
            protocol: "https");
        if (string.IsNullOrWhiteSpace(callbackUrl))
        {
            TempData["PaymentError"] = _localizer["PaymentCouldNotBeStarted"].Value;
            return RedirectToAction(nameof(MyReservations));
        }

        var payment = await _paymentGateway.InitializePaymentAsync(
            result.ReservationId,
            userId,
            callbackUrl,
            HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
            cancellationToken);
        if (!payment.IsSuccess)
        {
            TempData["PaymentError"] = _localizer["PaymentCouldNotBeStarted"].Value;
            return RedirectToAction(nameof(MyReservations));
        }

        return View("~/Views/Payment/Checkout.cshtml", payment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await _reservationService.CancelReservationAsync(
            id,
            userId,
            cancellationToken);

        TempData[result ? "ReservationSuccess" : "ReservationError"] =
            result
                ? _localizer["ReservationCancelled"].Value
                : _localizer["ReservationCouldNotBeCancelled"].Value;

        return RedirectToAction(nameof(MyReservations));
    }
}
