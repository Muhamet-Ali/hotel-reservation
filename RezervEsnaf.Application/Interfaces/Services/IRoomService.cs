using RezervEsnaf.Application.DTOs.Rooms;

namespace RezervEsnaf.Application.Interfaces.Services;

public interface IRoomService
{
    Task<IReadOnlyList<AdminRoomListDto>> GetAllForAdminAsync(
        CancellationToken cancellationToken = default);

    Task<CreateRoomResultDto> CreateAsync(
        CreateRoomDto request,
        CancellationToken cancellationToken = default);

    Task<UpdateRoomDto?> GetForUpdateAsync(
        int roomId,
        CancellationToken cancellationToken = default);

    Task<UpdateRoomResultDto> UpdateAsync(
        UpdateRoomDto request,
        CancellationToken cancellationToken = default);

    Task<DeleteRoomDto?> GetForDeleteAsync(
        int roomId,
        CancellationToken cancellationToken = default);

    Task<DeleteRoomResultDto> DeleteAsync(
        int roomId,
        CancellationToken cancellationToken = default);

    Task<RoomsByTypeDto?> GetByRoomTypeIdAsync(
        int roomTypeId,
        DateTime checkInDate,
        DateTime checkOutDate,
        CancellationToken cancellationToken = default);

    Task<RoomsByTypeDto> GetAvailableAsync(
        DateTime checkInDate,
        DateTime checkOutDate,
        CancellationToken cancellationToken = default);

    Task<RoomDetailDto?> GetDetailByIdAsync(
        int roomId,
        CancellationToken cancellationToken = default);
}
