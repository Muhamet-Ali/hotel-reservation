using RezervEsnaf.Domain.Entities;

namespace RezervEsnaf.Application.Interfaces.Repositories;

public interface IRoomRepository
{
    Task<IReadOnlyList<Room>> GetAllForAdminAsync(
        CancellationToken cancellationToken = default);

    Task<bool> RoomNumberExistsAsync(
        string roomNumber,
        CancellationToken cancellationToken = default);

    Task<bool> RoomTypeExistsAsync(
        int roomTypeId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Room room,
        CancellationToken cancellationToken = default);

    Task<Room?> GetByIdForUpdateAsync(
        int roomId,
        CancellationToken cancellationToken = default);

    Task<bool> RoomNumberExistsForAnotherRoomAsync(
        string roomNumber,
        int excludedRoomId,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        CancellationToken cancellationToken = default);

    Task<Room?> GetByIdForDeleteAsync(
        int roomId,
        CancellationToken cancellationToken = default);

    Task<bool> HasReservationsAsync(
        int roomId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Room room,
        CancellationToken cancellationToken = default);

    Task<RoomType?> GetByRoomTypeIdAsync(
        int roomTypeId,
        DateTime checkInDate,
        DateTime checkOutDate,
        string? cultureCode,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Room>> GetAvailableAsync(
        DateTime checkInDate,
        DateTime checkOutDate,
        string? cultureCode,
        CancellationToken cancellationToken = default);

    Task<Room?> GetDetailByIdAsync(
        int roomId,
        string? cultureCode,
        CancellationToken cancellationToken = default);
}
