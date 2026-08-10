using Microsoft.AspNetCore.Http;
using RezervEsnaf.Application.DTOs.Rooms;
using RezervEsnaf.Application.DTOs.RoomTypes;

namespace RezervEsnaf.Areas.SuperAdmin.Models;

public class UpdateRoomViewModel
{
    public UpdateRoomDto Room { get; set; } = new();

    public IFormFile? Image1 { get; set; }

    public IFormFile? Image2 { get; set; }

    public IFormFile? Image3 { get; set; }

    public IReadOnlyList<RoomTypeListDto> RoomTypes { get; set; }
        = Array.Empty<RoomTypeListDto>();
}
