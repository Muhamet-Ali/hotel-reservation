using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using RezervEsnaf.Application.DTOs.Rooms;
using RezervEsnaf.Application.DTOs.RoomTypes;

namespace RezervEsnaf.Areas.SuperAdmin.Models;

public class CreateRoomViewModel
{
    public CreateRoomDto Room { get; set; } = new();

    [Display(Name = "Room images")]
    public List<IFormFile> Images { get; set; } = [];

    public IReadOnlyList<RoomTypeListDto> RoomTypes { get; set; }
        = Array.Empty<RoomTypeListDto>();
}
