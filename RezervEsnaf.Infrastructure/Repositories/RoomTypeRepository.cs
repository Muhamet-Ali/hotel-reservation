using Microsoft.EntityFrameworkCore;
using RezervEsnaf.Application.Interfaces.Repositories;
using RezervEsnaf.Domain.Entities;
using RezervEsnaf.Infrastructure.Persistence;

namespace RezervEsnaf.Infrastructure.Repositories;

public class RoomTypeRepository : IRoomTypeRepository
{
    private readonly AppDbContext _context;

    public RoomTypeRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<RoomType>> GetAllAsync(
        string? cultureCode = null,
        CancellationToken cancellationToken = default)
    {
        return await _context.RoomTypes
            .AsNoTracking()
            .Include(roomType => roomType.Translations.Where(item => item.CultureCode == cultureCode))
            .OrderBy(roomType => roomType.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> NameExistsAsync(string name, int? excludedId = null, CancellationToken cancellationToken = default)
    {
        return _context.RoomTypes.AnyAsync(
            item => item.Name == name && (!excludedId.HasValue || item.Id != excludedId.Value),
            cancellationToken);
    }

    public Task<RoomType?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.RoomTypes
            .Include(item => item.Translations)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
    }

    public async Task AddAsync(RoomType roomType, CancellationToken cancellationToken = default)
    {
        await _context.RoomTypes.AddAsync(roomType, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}
