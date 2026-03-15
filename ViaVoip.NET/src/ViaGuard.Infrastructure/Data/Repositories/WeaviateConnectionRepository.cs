using Microsoft.EntityFrameworkCore;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;
using ViaGuard.Infrastructure.Data;

namespace ViaGuard.Infrastructure.Data.Repositories;

public class WeaviateConnectionRepository : IWeaviateConnectionRepository
{
    private readonly ViaGuardDbContext _db;

    public WeaviateConnectionRepository(ViaGuardDbContext db) => _db = db;

    public async Task<IReadOnlyList<WeaviateConnectionEntity>> GetAllAsync(CancellationToken ct = default)
    {
        return await _db.WeaviateDbs.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct).ConfigureAwait(false);
    }

    public async Task<WeaviateConnectionEntity?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.WeaviateDbs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct).ConfigureAwait(false);
    }

    public async Task<WeaviateConnectionEntity> AddAsync(WeaviateConnectionEntity entity, CancellationToken ct = default)
    {
        _db.WeaviateDbs.Add(entity);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return entity;
    }
}
