using RezervEsnaf.Domain.Entities;

namespace RezervEsnaf.Application.Interfaces.Repositories;

public interface IRoomTypeRepository
{
    Task<IReadOnlyList<RoomType>> GetAllAsync(string? cultureCode = null, CancellationToken cancellationToken = default);
    Task<bool> NameExistsAsync(string name, int? excludedId = null, CancellationToken cancellationToken = default);
    Task<RoomType?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default);
    Task AddAsync(RoomType roomType, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
