using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RezervEsnaf.Domain.Entities
{
    public class Room:BaseEntity
    {
        public string Name { get; set; }
        public string RoomNumber { get; set; }
        public string Description { get; set; }
        public int BedCount { get; set; }
        public decimal? OldPrice { get; set; }
        public decimal NewPrice { get; set; }
        
        public int RoomTypeId { get; set; }
        public RoomType RoomType { get; set; }

        public List<RoomImage> Images { get; set; } = new List<RoomImage>();

        public ICollection<ReservationRoom> ReservationRooms { get; set; } = [];

        public ICollection<RoomTranslation> Translations { get; set; } = [];

    }
}
