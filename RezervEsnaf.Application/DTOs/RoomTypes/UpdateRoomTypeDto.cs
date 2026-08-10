using System.ComponentModel.DataAnnotations;

namespace RezervEsnaf.Application.DTOs.RoomTypes;

public class UpdateRoomTypeDto : CreateRoomTypeDto
{
    public int Id { get; set; }
}
