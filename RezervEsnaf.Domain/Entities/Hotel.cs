using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RezervEsnaf.Domain.Entities
{
    public class Hotel:BaseEntity
    {
        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string LogoFileName { get; set; } = string.Empty;

        public string HeroImageFileName { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public string MapUrl { get; set; } = string.Empty;
    }
}
