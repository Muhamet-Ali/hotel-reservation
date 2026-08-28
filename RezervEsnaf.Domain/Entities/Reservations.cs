using RezervEsnaf.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RezervEsnaf.Domain.Entities
{
    public class Reservations:BaseEntity
    {
        public string UserId { get; set; } = string.Empty;
        public AppUser User { get; set; } = null!;


        public DateTime CheckInDate { get; set; }

        public DateTime CheckOutDate { get; set; }

        public int GuestCount { get; set; } = 1;

        public decimal TotalPrice { get; set; }

        public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

        public DateTime? PaymentExpiresAt { get; set; }

        public string ReservationCode { get; set; } = string.Empty;


        public ICollection<ReservationRoom> ReservationRooms { get; set; } = [];

        public ICollection<ReservationGuest> ReservationGuests { get; set; } = [];

        public ICollection<Payment> Payments { get; set; } = [];
    }
}
