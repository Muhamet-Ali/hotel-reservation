using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using RezervEsnaf.Application.Interfaces.Payments;
using RezervEsnaf.Localization;

namespace RezervEsnaf.Controllers;

public sealed class PaymentController : Controller
{
    private readonly IPaymentGateway _paymentGateway;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public PaymentController(
        IPaymentGateway paymentGateway,
        IStringLocalizer<SharedResource> localizer)
    {
        _paymentGateway = paymentGateway;
        _localizer = localizer;
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(
        int reservationId,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var callbackUrl = Url.Action(
            nameof(Callback),
            "Payment",
            values: null,
            protocol: "https");
        if (string.IsNullOrWhiteSpace(callbackUrl))
        {
            return Problem(_localizer["PaymentCouldNotBeStarted"].Value);
        }

        var buyerIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
        var result = await _paymentGateway.InitializePaymentAsync(
            reservationId,
            userId,
            callbackUrl,
            buyerIp,
            cancellationToken);

        if (!result.IsSuccess)
        {
            TempData["PaymentError"] = _localizer["PaymentCouldNotBeStarted"].Value;
            return RedirectToAction("MyReservations", "Reservations");
        }

        return View(result);
    }

    [AllowAnonymous]
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Callback(
        [FromForm] string? token,
        CancellationToken cancellationToken)
    {
        var result = await _paymentGateway.VerifyPaymentAsync(token ?? string.Empty, cancellationToken);
        TempData["PaymentSucceeded"] = result.IsSuccess;
        TempData["PaymentReservationCode"] = result.ReservationCode;
        return RedirectToAction(nameof(Result));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Result()
    {
        ViewData["Success"] = TempData["PaymentSucceeded"] as bool? == true;
        ViewData["ReservationCode"] = TempData["PaymentReservationCode"] as string;
        return View();
    }
}
