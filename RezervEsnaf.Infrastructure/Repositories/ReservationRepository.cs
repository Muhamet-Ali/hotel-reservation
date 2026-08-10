using System.Data;
using Microsoft.EntityFrameworkCore;
using RezervEsnaf.Application.Interfaces.Repositories;
using RezervEsnaf.Domain.Entities;
using RezervEsnaf.Domain.Enums;
using RezervEsnaf.Infrastructure.Persistence;

namespace RezervEsnaf.Infrastructure.Repositories;

public class ReservationRepository : IReservationRepository
{
    private readonly AppDbContext _context;

    public ReservationRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Reservations>> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Reservations
            .AsNoTracking()
            .Where(reservation => reservation.UserId == userId)
            .Include(reservation => reservation.ReservationRooms)
                .ThenInclude(reservationRoom => reservationRoom.Room)
                    .ThenInclude(room => room.RoomType)
            .AsSplitQuery()
            .OrderByDescending(reservation => reservation.CheckInDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<Reservations?> CreateIfRoomAvailableAsync(
        string userId,
        int roomId,
        DateTime checkInDate,
        DateTime checkOutDate,
        int guestCount,
        string reservationCode,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);



        var room = await _context.Rooms
            .FromSqlInterpolated(
                $"SELECT * FROM [Rooms] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {roomId}")
            .SingleOrDefaultAsync(cancellationToken);




        if (room is null)
        {
            return null;
        }

        var hasConflictingReservation =
            await _context.ReservationRooms.AnyAsync(
                reservationRoom =>
                    reservationRoom.RoomId == roomId
                    && reservationRoom.Reservation.Status
                        != ReservationStatus.Cancelled
                    && reservationRoom.Reservation.CheckInDate
                        < checkOutDate
                    && reservationRoom.Reservation.CheckOutDate
                        > checkInDate,
                cancellationToken);

        if (hasConflictingReservation)
        {
            return null;
        }

        var nightCount =
            (checkOutDate.Date - checkInDate.Date).Days;

        var reservation = new Reservations
        {
            UserId = userId,
            CheckInDate = checkInDate.Date,
            CheckOutDate = checkOutDate.Date,
            GuestCount = guestCount,
            TotalPrice = room.NewPrice * nightCount,
            Status = ReservationStatus.Pending,
            ReservationCode = reservationCode,
            ReservationRooms =
            [
                new ReservationRoom
                {
                    RoomId = room.Id,
                    PricePerNight = room.NewPrice
                }
            ]
        };

        _context.Reservations.Add(reservation);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return reservation;
    }
}
