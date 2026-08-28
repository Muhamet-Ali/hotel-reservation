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

    Task<bool> CancelReservationAsync(
        int reservationId,
        string userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdminReservationListDto>> GetAllForAdminAsync(
        AdminReservationFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<bool> CancelReservationForAdminAsync(
        int reservationId,
        CancellationToken cancellationToken = default);
}
