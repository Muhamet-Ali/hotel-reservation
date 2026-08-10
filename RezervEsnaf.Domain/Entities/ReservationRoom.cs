namespace RezervEsnaf.Domain.Entities;

public class ReservationRoom : BaseEntity
{
    public int ReservationId { get; set; }

    public int RoomId { get; set; }

    
    public decimal PricePerNight { get; set; } //rezf yapildigindaki anda fiyat

    public Reservations Reservation { get; set; } = null!;

    public Room Room { get; set; } = null!;
}
