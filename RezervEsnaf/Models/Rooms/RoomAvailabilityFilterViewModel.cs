using RezervEsnaf.Application.DTOs.Rooms;

namespace RezervEsnaf.Models.Rooms;

public class RoomAvailabilityFilterViewModel
{
    public int RoomTypeId { get; set; }

    public DateTime CheckInDate { get; set; }

    public DateTime CheckOutDate { get; set; }

    public RoomsByTypeDto? Result { get; set; }
}
