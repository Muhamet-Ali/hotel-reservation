using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RezervEsnaf.Domain.Entities;

namespace RezervEsnaf.Infrastructure.Persistence;

public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Hotel> Hotels => Set<Hotel>();
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<RoomTypeTranslation> RoomTypeTranslations => Set<RoomTypeTranslation>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<RoomTranslation> RoomTranslations => Set<RoomTranslation>();
    public DbSet<RoomImage> RoomImages => Set<RoomImage>();
    public DbSet<Reservations> Reservations => Set<Reservations>();
    public DbSet<Guest> Guests => Set<Guest>();
    public DbSet<ReservationRoom> ReservationRooms => Set<ReservationRoom>();
    public DbSet<ReservationGuest> ReservationGuests => Set<ReservationGuest>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);//identity icin

        modelBuilder.Entity<Room>()
            .HasIndex(room => room.RoomNumber)
            .IsUnique();

        modelBuilder.Entity<RoomTranslation>()
            .HasIndex(translation => new
            {
                translation.RoomId,
                translation.CultureCode
            })
            .IsUnique();

        modelBuilder.Entity<RoomTypeTranslation>()
            .HasIndex(translation => new
            {
                translation.RoomTypeId,
                translation.CultureCode
            })
            .IsUnique();

        modelBuilder.Entity<RoomTranslation>()
            .Property(translation => translation.CultureCode)
            .HasMaxLength(10)
            .IsRequired();

        modelBuilder.Entity<RoomTranslation>()
            .Property(translation => translation.Name)
            .HasMaxLength(100)
            .IsRequired();

        modelBuilder.Entity<RoomTranslation>()
            .Property(translation => translation.Description)
            .HasMaxLength(1000)
            .IsRequired();

        modelBuilder.Entity<RoomTypeTranslation>()
            .Property(translation => translation.CultureCode)
            .HasMaxLength(10)
            .IsRequired();

        modelBuilder.Entity<RoomTypeTranslation>()
            .Property(translation => translation.Name)
            .HasMaxLength(100)
            .IsRequired();

        modelBuilder.Entity<RoomTypeTranslation>()
            .Property(translation => translation.Description)
            .HasMaxLength(1000)
            .IsRequired();

        modelBuilder.Entity<Reservations>()
            .HasIndex(reservation => reservation.ReservationCode)
            .IsUnique();

        modelBuilder.Entity<ReservationRoom>()
            .HasIndex(reservationRoom => new
            {
                reservationRoom.ReservationId,
                reservationRoom.RoomId
            })
            .IsUnique();

        modelBuilder.Entity<ReservationGuest>()
            .HasIndex(reservationGuest => new
            {
                reservationGuest.ReservationId,
                reservationGuest.GuestId
            })
            .IsUnique();

        modelBuilder.Entity<Reservations>()
            .Property(reservation => reservation.TotalPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<ReservationRoom>()
            .Property(reservationRoom => reservationRoom.PricePerNight)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Room>()
            .Property(room => room.OldPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Room>()
            .Property(room => room.NewPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Payment>()
            .Property(payment => payment.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Payment>()
            .Property(payment => payment.Token)
            .HasMaxLength(200);

        modelBuilder.Entity<Payment>()
            .Property(payment => payment.ConversationId)
            .HasMaxLength(100);

        modelBuilder.Entity<Payment>()
            .Property(payment => payment.TransactionNumber)
            .HasMaxLength(100);

        modelBuilder.Entity<Payment>()
            .HasIndex(payment => payment.Token)
            .IsUnique()
            .HasFilter("[Token] <> N''");

        modelBuilder.Entity<Payment>()
            .HasIndex(payment => payment.ReservationId)
            .IsUnique()
            .HasFilter("[Status] = 2");

        modelBuilder.Entity<Room>()
            .HasOne(room => room.RoomType)
            .WithMany(roomType => roomType.Rooms)
            .HasForeignKey(room => room.RoomTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RoomImage>()
            .HasOne(roomImage => roomImage.Room)
            .WithMany(room => room.Images)
            .HasForeignKey(roomImage => roomImage.RoomId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RoomTranslation>()
            .HasOne(translation => translation.Room)
            .WithMany(room => room.Translations)
            .HasForeignKey(translation => translation.RoomId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RoomTypeTranslation>()
            .HasOne(translation => translation.RoomType)
            .WithMany(roomType => roomType.Translations)
            .HasForeignKey(translation => translation.RoomTypeId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Reservations>()
            .HasOne(reservation => reservation.User)
            .WithMany(user => user.Reservations)
            .HasForeignKey(reservation => reservation.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ReservationRoom>()
            .HasOne(reservationRoom => reservationRoom.Reservation)
            .WithMany(reservation => reservation.ReservationRooms)
            .HasForeignKey(reservationRoom => reservationRoom.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ReservationRoom>()
            .HasOne(reservationRoom => reservationRoom.Room)
            .WithMany(room => room.ReservationRooms)
            .HasForeignKey(reservationRoom => reservationRoom.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ReservationGuest>()
            .HasOne(reservationGuest => reservationGuest.Reservation)
            .WithMany(reservation => reservation.ReservationGuests)
            .HasForeignKey(reservationGuest => reservationGuest.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ReservationGuest>()
            .HasOne(reservationGuest => reservationGuest.Guest)
            .WithMany(guest => guest.ReservationGuests)
            .HasForeignKey(reservationGuest => reservationGuest.GuestId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Payment>()
            .HasOne(payment => payment.Reservation)
            .WithMany(reservation => reservation.Payments)
            .HasForeignKey(payment => payment.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
