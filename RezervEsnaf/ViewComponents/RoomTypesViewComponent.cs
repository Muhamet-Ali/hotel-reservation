using Microsoft.AspNetCore.Mvc;
using RezervEsnaf.Application.Interfaces.Services;

namespace RezervEsnaf.ViewComponents;

public class RoomTypesViewComponent : ViewComponent
{
    private readonly IRoomTypeService _roomTypeService;

    public RoomTypesViewComponent(IRoomTypeService roomTypeService)
    {
        _roomTypeService = roomTypeService;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var roomTypes = await _roomTypeService.GetAllAsync(
            HttpContext.RequestAborted);

        return View(roomTypes);
    }
}
