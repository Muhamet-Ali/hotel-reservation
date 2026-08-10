using RezervEsnaf.Domain.Entities;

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
}
