namespace RezervEsnaf.Domain.Entities;

public class ReservationGuest : BaseEntity
{
    public int ReservationId { get; set; }

    public int GuestId { get; set; }


    public Reservations Reservation { get; set; } = null!;

    public Guest Guest { get; set; } = null!;
}
