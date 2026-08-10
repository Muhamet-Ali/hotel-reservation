using Microsoft.AspNetCore.Identity;

namespace RezervEsnaf.Domain.Entities;

public class AppUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public ICollection<Reservations> Reservations { get; set; } = new List<Reservations>();
}
