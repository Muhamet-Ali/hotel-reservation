using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using RezervEsnaf.Application.Interfaces.Services;
using RezervEsnaf.Localization;
using RezervEsnaf.Models.Rooms;

namespace RezervEsnaf.Controllers;

public class RoomsController : Controller
{
    private readonly IRoomService _roomService;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public RoomsController(
        IRoomService roomService,
        IStringLocalizer<SharedResource> localizer)
    {
        _roomService = roomService;
        _localizer = localizer;
    }

    public async Task<IActionResult> ByType(
        int roomTypeId,
        DateTime? checkInDate,
        DateTime? checkOutDate,
        CancellationToken cancellationToken)
    {
        if (roomTypeId <= 0)
        {
            return NotFound();
        }

        var today = DateTime.Today;
        var requestedCheckInDate = (checkInDate ?? today).Date;
        var requestedCheckOutDate = (checkOutDate ?? today.AddDays(2)).Date;

        var model = new RoomAvailabilityFilterViewModel
        {
            RoomTypeId = roomTypeId,
            CheckInDate = requestedCheckInDate,
            CheckOutDate = requestedCheckOutDate
        };

        if (requestedCheckInDate < today)
        {
            ModelState.AddModelError(
                nameof(model.CheckInDate),
                _localizer["CheckInCannotBePast"]);
        }

        if (requestedCheckOutDate <= requestedCheckInDate)
        {
            ModelState.AddModelError(
                nameof(model.CheckOutDate),
                _localizer["CheckOutMustBeLater"]);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        model.Result = await _roomService.GetByRoomTypeIdAsync(
            roomTypeId,
            requestedCheckInDate,
            requestedCheckOutDate,
            cancellationToken);

        if (model.Result is null)
        {
            return NotFound();
        }

        return View(model);
    }

    public async Task<IActionResult> Search(
        DateTime? checkInDate,
        DateTime? checkOutDate,
        CancellationToken cancellationToken)
    {
        var today = DateTime.Today;
        var requestedCheckInDate = (checkInDate ?? today).Date;
        var requestedCheckOutDate = (checkOutDate ?? today.AddDays(2)).Date;

        var model = new RoomAvailabilityFilterViewModel
        {
            CheckInDate = requestedCheckInDate,
            CheckOutDate = requestedCheckOutDate
        };

        if (requestedCheckInDate < today)
        {
            ModelState.AddModelError(
                nameof(model.CheckInDate),
                _localizer["CheckInCannotBePast"]);
        }

        if (requestedCheckOutDate <= requestedCheckInDate)
        {
            ModelState.AddModelError(
                nameof(model.CheckOutDate),
                _localizer["CheckOutMustBeLater"]);
        }

        if (ModelState.IsValid)
        {
            model.Result = await _roomService.GetAvailableAsync(
                requestedCheckInDate,
                requestedCheckOutDate,
                cancellationToken);
        }

        return View("ByType", model);
    }

    [HttpGet]
    public async Task<IActionResult> Detail(
        int id,
        DateTime? checkInDate,
        DateTime? checkOutDate,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return NotFound();
        }

        var room = await _roomService.GetDetailByIdAsync(
            id,
            cancellationToken);

        if (room is null)
        {
            return NotFound();
        }

        var today = DateTime.Today;
        var selectedCheckInDate = (checkInDate ?? today).Date;

        if (selectedCheckInDate < today)
        {
            selectedCheckInDate = today;
        }

        var selectedCheckOutDate =
            (checkOutDate ?? selectedCheckInDate.AddDays(2)).Date;

        if (selectedCheckOutDate <= selectedCheckInDate)
        {
            selectedCheckOutDate = selectedCheckInDate.AddDays(2);
        }

        ViewData["CheckInDate"] =
            selectedCheckInDate.ToString("yyyy-MM-dd");
        ViewData["CheckOutDate"] =
            selectedCheckOutDate.ToString("yyyy-MM-dd");

        return View(room);
    }
}
