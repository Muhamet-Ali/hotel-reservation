using RezervEsnaf.Domain.Entities;
using RezervEsnaf.Application.DTOs.Reservations;

namespace RezervEsnaf.Application.Interfaces.Repositories;

public interface IReservationRepository
{
    Task<IReadOnlyList<Reservations>> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<Reservations?> CreateIfRoomAvailableAsync(
        string userId,
        int roomId,
        DateTime checkInDate,
        DateTime checkOutDate,
        int guestCount,
        string reservationCode,
        CancellationToken cancellationToken = default);

    Task<bool> CancelByIdAndUserIdAsync(
        int reservationId,
        string userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reservations>> GetAllForAdminAsync(
        AdminReservationFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<bool> CancelByIdForAdminAsync(
        int reservationId,
        CancellationToken cancellationToken = default);
}
