using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace RezervEsnaf.Domain.Entities
{
    public class RoomImage:BaseEntity
    {
        public string ImageName { get; set; }
        public int RoomId { get; set; }
        public Room Room { get; set; }
    }
}
