using Microsoft.EntityFrameworkCore;
using RezervEsnaf.Application.Interfaces.Repositories;
using RezervEsnaf.Domain.Entities;
using RezervEsnaf.Domain.Enums;
using RezervEsnaf.Infrastructure.Persistence;

namespace RezervEsnaf.Infrastructure.Repositories;

public class RoomRepository : IRoomRepository
{
    private readonly AppDbContext _context;

    public RoomRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Room>> GetAllForAdminAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Rooms
            .AsNoTracking()
            .Include(room => room.RoomType)
            .OrderBy(room => room.RoomNumber)
            .ThenBy(room => room.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> RoomNumberExistsAsync(
        string roomNumber,
        CancellationToken cancellationToken = default)
    {
        return await _context.Rooms.AnyAsync(
            room => room.RoomNumber == roomNumber,
            cancellationToken);
    }

    public async Task<bool> RoomTypeExistsAsync(
        int roomTypeId,
        CancellationToken cancellationToken = default)
    {
        return await _context.RoomTypes.AnyAsync(
            roomType => roomType.Id == roomTypeId,
            cancellationToken);
    }

    public async Task AddAsync(
        Room room,
        CancellationToken cancellationToken = default)
    {
        await _context.Rooms.AddAsync(room, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Room?> GetByIdForUpdateAsync(
        int roomId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Rooms
            .Include(room => room.Images)
            .Include(room => room.Translations)
            .SingleOrDefaultAsync(room => room.Id == roomId, cancellationToken);
    }

    public async Task<bool> RoomNumberExistsForAnotherRoomAsync(
        string roomNumber,
        int excludedRoomId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Rooms.AnyAsync(
            room => room.RoomNumber == roomNumber && room.Id != excludedRoomId,
            cancellationToken);
    }

    public async Task UpdateAsync(
        CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Room?> GetByIdForDeleteAsync(
        int roomId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Rooms
            .Include(room => room.RoomType)
            .Include(room => room.Images)
            .SingleOrDefaultAsync(room => room.Id == roomId, cancellationToken);
    }

    public async Task<bool> HasReservationsAsync(
        int roomId,
        CancellationToken cancellationToken = default)
    {
        return await _context.ReservationRooms.AnyAsync(
            reservationRoom => reservationRoom.RoomId == roomId,
            cancellationToken);
    }

    public async Task DeleteAsync(
        Room room,
        CancellationToken cancellationToken = default)
    {
        _context.Rooms.Remove(room);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<RoomType?> GetByRoomTypeIdAsync(
        int roomTypeId,
        DateTime checkInDate,
        DateTime checkOutDate,
        string? cultureCode,
        CancellationToken cancellationToken = default)
    {
        return await _context.RoomTypes
            .AsNoTracking()
            .Include(roomType => roomType.Translations.Where(item => item.CultureCode == cultureCode))
            .Include(roomType => roomType.Rooms.Where(room =>
                !room.ReservationRooms.Any(reservationRoom =>
                    reservationRoom.Reservation.Status != ReservationStatus.Cancelled
                    && reservationRoom.Reservation.CheckInDate < checkOutDate
                    && reservationRoom.Reservation.CheckOutDate > checkInDate)))
                .ThenInclude(room => room.Images)
            .Include(roomType => roomType.Rooms)
                .ThenInclude(room => room.Translations.Where(item => item.CultureCode == cultureCode))
            .SingleOrDefaultAsync(
                roomType => roomType.Id == roomTypeId,
                cancellationToken);
    }


    public async Task<IReadOnlyList<Room>> GetAvailableAsync(
        DateTime checkInDate,
        DateTime checkOutDate,
        string? cultureCode,
        CancellationToken cancellationToken = default)
    {
        return await _context.Rooms
            .AsNoTracking()
            .Where(room => !room.ReservationRooms.Any(reservationRoom =>
                reservationRoom.Reservation.Status != ReservationStatus.Cancelled
                && reservationRoom.Reservation.CheckInDate < checkOutDate
                && reservationRoom.Reservation.CheckOutDate > checkInDate))
            .Include(room => room.RoomType)
                .ThenInclude(roomType => roomType.Translations.Where(item => item.CultureCode == cultureCode))
            .Include(room => room.Images)
            .Include(room => room.Translations.Where(item => item.CultureCode == cultureCode))
            .OrderBy(room => room.RoomTypeId)
            .ThenBy(room => room.RoomNumber)
            .ToListAsync(cancellationToken);
    }






    public async Task<Room?> GetDetailByIdAsync(
        int roomId,
        string? cultureCode,
        CancellationToken cancellationToken = default)
    {
        return await _context.Rooms
            .AsNoTracking()
            .Include(room => room.RoomType)
                .ThenInclude(roomType => roomType.Translations.Where(item => item.CultureCode == cultureCode))
            .Include(room => room.Images)
            .Include(room => room.Translations.Where(item => item.CultureCode == cultureCode))
            .SingleOrDefaultAsync(
                room => room.Id == roomId,
                cancellationToken);
    }
}
