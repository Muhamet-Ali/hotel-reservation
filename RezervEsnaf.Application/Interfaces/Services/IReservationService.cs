using RezervEsnaf.Application.DTOs.Reservations;

namespace RezervEsnaf.Application.Interfaces.Services;

public interface IReservationService
{
    Task<IReadOnlyList<MyReservationListDto>> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<ReservationCreatedDto?> CreateAsync(
        string userId,
        CreateReservationDto request,
        CancellationToken cancellationToken = default);
}
