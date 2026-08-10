using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RezervEsnaf.Application.DTOs.Rooms;
using RezervEsnaf.Application.Interfaces.Services;
using RezervEsnaf.Areas.SuperAdmin.Models;
using RezervEsnaf.Domain.Constants;
using RezervEsnaf.Services;

namespace RezervEsnaf.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = AppRoles.SuperAdmin)]
public class RoomsController : Controller
{
    private readonly IRoomService _roomService;
    private readonly IRoomTypeService _roomTypeService;
    private readonly IRoomImageStorage _roomImageStorage;

    public RoomsController(
        IRoomService roomService,
        IRoomTypeService roomTypeService,
        IRoomImageStorage roomImageStorage)
    {
        _roomService = roomService;
        _roomTypeService = roomTypeService;
        _roomImageStorage = roomImageStorage;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var rooms = await _roomService.GetAllForAdminAsync(cancellationToken);

        return View(rooms);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        return View(new CreateRoomViewModel
        {
            RoomTypes = await _roomTypeService.GetAllAsync(cancellationToken)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestFormLimits(MultipartBodyLengthLimit = 20 * 1024 * 1024)]
    public async Task<IActionResult> Create(
        CreateRoomViewModel model,
        CancellationToken cancellationToken)
    {
        ValidateImages(model.Images);

        if (!ModelState.IsValid)
        {
            await LoadRoomTypesAsync(model, cancellationToken);
            return View(model);
        }

        IReadOnlyList<string> savedImageNames = Array.Empty<string>();

        try
        {
            savedImageNames = await _roomImageStorage.SaveAsync(model.Images, cancellationToken);
            model.Room.ImageNames = savedImageNames;

            var result = await _roomService.CreateAsync(model.Room, cancellationToken);

            if (!result.Succeeded)
            {
                await _roomImageStorage.DeleteAsync(savedImageNames, CancellationToken.None);
                ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "The room could not be created.");
                await LoadRoomTypesAsync(model, cancellationToken);
                return View(model);
            }
        }
        catch (IOException)
        {
            await _roomImageStorage.DeleteAsync(savedImageNames, CancellationToken.None);
            ModelState.AddModelError(string.Empty, "An error occurred while saving the images.");
            await LoadRoomTypesAsync(model, cancellationToken);
            return View(model);
        }

        TempData["SuccessMessage"] = "The room and its 3 images were created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Update(int id, CancellationToken cancellationToken)
    {
        var room = await _roomService.GetForUpdateAsync(id, cancellationToken);

        if (room is null)
        {
            return NotFound();
        }

        return View(new UpdateRoomViewModel
        {
            Room = room,
            RoomTypes = await _roomTypeService.GetAllAsync(cancellationToken)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestFormLimits(MultipartBodyLengthLimit = 20 * 1024 * 1024)]
    public async Task<IActionResult> Update(
        int id,
        UpdateRoomViewModel model,
        CancellationToken cancellationToken)
    {
        if (id != model.Room.Id)
        {
            return BadRequest();
        }

        var replacementImages = GetReplacementImages(model);
        ValidateReplacementImages(replacementImages.Select(item => item.File));

        var currentRoom = await _roomService.GetForUpdateAsync(id, cancellationToken);

        if (currentRoom is null)
        {
            return NotFound();
        }

        model.Room.Images = currentRoom.Images;

        if (!ModelState.IsValid)
        {
            await LoadRoomTypesAsync(model, cancellationToken);
            return View(model);
        }

        IReadOnlyList<string> savedImageNames = Array.Empty<string>();

        try
        {
            if (replacementImages.Count > 0)
            {
                savedImageNames = await _roomImageStorage.SaveAsync(
                    replacementImages.Select(item => item.File).ToList(),
                    cancellationToken);

                model.Room.Images = currentRoom.Images
                    .Select(image => new UpdateRoomImageDto
                    {
                        Id = image.Id,
                        ImageName = image.ImageName
                    })
                    .ToList();

                for (var index = 0; index < replacementImages.Count; index++)
                {
                    model.Room.Images[replacementImages[index].SlotIndex].NewImageName =
                        savedImageNames[index];
                }
            }

            var result = await _roomService.UpdateAsync(model.Room, cancellationToken);

            if (!result.Succeeded)
            {
                await _roomImageStorage.DeleteAsync(savedImageNames, CancellationToken.None);
                ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "The room could not be updated.");
                model.Room.Images = currentRoom.Images;
                await LoadRoomTypesAsync(model, cancellationToken);
                return View(model);
            }

            try
            {
                await _roomImageStorage.DeleteAsync(
                    result.ReplacedImageNames,
                    CancellationToken.None);
            }
            catch (IOException)
            {
                TempData["WarningMessage"] =
                    "The room was updated, but one of the old image files could not be removed.";
            }
        }
        catch (IOException)
        {
            await _roomImageStorage.DeleteAsync(savedImageNames, CancellationToken.None);
            ModelState.AddModelError(string.Empty, "An error occurred while updating the images.");
            model.Room.Images = currentRoom.Images;
            await LoadRoomTypesAsync(model, cancellationToken);
            return View(model);
        }

        TempData["SuccessMessage"] = "The room was updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        var room = await _roomService.GetForDeleteAsync(id, cancellationToken);

        if (room is null)
        {
            return NotFound();
        }

        return View(room);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _roomService.DeleteAsync(id, cancellationToken);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "The room could not be deleted.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        try
        {
            await _roomImageStorage.DeleteAsync(
                result.DeletedImageNames,
                CancellationToken.None);
        }
        catch (IOException)
        {
            TempData["WarningMessage"] =
                "The room was deleted, but one or more image files could not be removed.";
        }

        TempData["SuccessMessage"] = "The room was deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    private void ValidateImages(IReadOnlyList<IFormFile> images)
    {
        if (images.Count != 3)
        {
            ModelState.AddModelError(nameof(CreateRoomViewModel.Images), "You must select exactly 3 images.");
            return;
        }

        foreach (var image in images)
        {
            if (image.Length == 0 || image.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError(nameof(CreateRoomViewModel.Images), "Each image must be 5 MB or smaller.");
            }

            if (!RoomImageStorage.HasAllowedExtension(image))
            {
                ModelState.AddModelError(nameof(CreateRoomViewModel.Images), "Only JPG, PNG or WEBP images are allowed.");
            }
        }
    }

    private void ValidateReplacementImages(IEnumerable<IFormFile> images)
    {
        foreach (var image in images)
        {
            if (image.Length == 0 || image.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError(string.Empty, "Each image must be 5 MB or smaller.");
            }

            if (!RoomImageStorage.HasAllowedExtension(image))
            {
                ModelState.AddModelError(string.Empty, "Only JPG, PNG or WEBP images are allowed.");
            }
        }
    }

    private static List<(int SlotIndex, IFormFile File)> GetReplacementImages(
        UpdateRoomViewModel model)
    {
        var images = new[] { model.Image1, model.Image2, model.Image3 };

        return images
            .Select((file, index) => (SlotIndex: index, File: file))
            .Where(item => item.File is not null)
            .Select(item => (item.SlotIndex, item.File!))
            .ToList();
    }

    private async Task LoadRoomTypesAsync(
        CreateRoomViewModel model,
        CancellationToken cancellationToken)
    {
        model.RoomTypes = await _roomTypeService.GetAllAsync(cancellationToken);
    }

    private async Task LoadRoomTypesAsync(
        UpdateRoomViewModel model,
        CancellationToken cancellationToken)
    {
        model.RoomTypes = await _roomTypeService.GetAllAsync(cancellationToken);
    }
}
