using RezervEsnaf.Application.DTOs.RoomTypes;

namespace RezervEsnaf.Application.Interfaces.Services;

public interface IRoomTypeService
{
    Task<IReadOnlyList<RoomTypeListDto>> GetAllAsync(
        CancellationToken cancellationToken = default);
    Task<RoomTypeOperationResultDto> CreateAsync(CreateRoomTypeDto request, CancellationToken cancellationToken = default);
    Task<UpdateRoomTypeDto?> GetForUpdateAsync(int id, CancellationToken cancellationToken = default);
    Task<RoomTypeOperationResultDto> UpdateAsync(UpdateRoomTypeDto request, CancellationToken cancellationToken = default);
}
