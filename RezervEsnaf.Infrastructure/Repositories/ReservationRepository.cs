using System.Data;
using Microsoft.EntityFrameworkCore;
using RezervEsnaf.Application.DTOs.Reservations;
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

    public async Task<IReadOnlyList<Reservations>> GetAllForAdminAsync(
        AdminReservationFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Reservations
            .AsNoTracking()
            .Include(reservation => reservation.User)
            .Include(reservation => reservation.ReservationRooms)
                .ThenInclude(reservationRoom => reservationRoom.Room)
                    .ThenInclude(room => room.RoomType)
            .AsSplitQuery()
            .AsQueryable();

        var searchTerm = filter.SearchTerm?.Trim();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(reservation =>
                reservation.ReservationCode.Contains(searchTerm)
                || reservation.User.Email!.Contains(searchTerm)
                || (reservation.User.FirstName + " " + reservation.User.LastName)
                    .Contains(searchTerm));
        }

        var roomNumber = filter.RoomNumber?.Trim();
        if (!string.IsNullOrWhiteSpace(roomNumber))
        {
            query = query.Where(reservation =>
                reservation.ReservationRooms.Any(reservationRoom =>
                    reservationRoom.Room.RoomNumber.Contains(roomNumber)));
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(reservation => reservation.Status == filter.Status.Value);
        }

        if (filter.CheckInFrom.HasValue)
        {
            var checkInFrom = filter.CheckInFrom.Value.Date;
            query = query.Where(reservation => reservation.CheckInDate >= checkInFrom);
        }

        if (filter.CheckInTo.HasValue)
        {
            var checkInTo = filter.CheckInTo.Value.Date;
            query = query.Where(reservation => reservation.CheckInDate <= checkInTo);
        }

        return await query
            .OrderByDescending(reservation => reservation.CreatedAt)
            .ThenByDescending(reservation => reservation.Id)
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
                    && (reservationRoom.Reservation.Status != ReservationStatus.Pending
                        || reservationRoom.Reservation.PaymentExpiresAt == null
                        || reservationRoom.Reservation.PaymentExpiresAt > DateTime.UtcNow)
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
            PaymentExpiresAt = DateTime.UtcNow.AddMinutes(30),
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

    public async Task<bool> CancelByIdAndUserIdAsync(
        int reservationId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var reservation = await _context.Reservations
            .FirstOrDefaultAsync(
                item => item.Id == reservationId
                    && item.UserId == userId,
                cancellationToken);

        if (reservation is null
            || reservation.Status == ReservationStatus.Cancelled
            || reservation.CheckInDate.Date <= DateTime.Today)
        {
            return false;
        }

        reservation.Status = ReservationStatus.Cancelled;
        reservation.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> CancelByIdForAdminAsync(
        int reservationId,
        CancellationToken cancellationToken = default)
    {
        var reservation = await _context.Reservations
            .SingleOrDefaultAsync(
                item => item.Id == reservationId,
                cancellationToken);

        if (reservation is null
            || reservation.Status == ReservationStatus.Cancelled
            || reservation.CheckInDate.Date <= DateTime.Today)
        {
            return false;
        }

        reservation.Status = ReservationStatus.Cancelled;
        reservation.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
