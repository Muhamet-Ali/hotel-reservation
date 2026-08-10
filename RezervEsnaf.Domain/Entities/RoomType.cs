using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RezervEsnaf.Domain.Entities
{
    public class RoomType:BaseEntity
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string ImageName {  get; set; }

        public List<Room> Rooms { get; set; }=new List<Room>();

        public ICollection<RoomTypeTranslation> Translations { get; set; } = [];

    }
}
