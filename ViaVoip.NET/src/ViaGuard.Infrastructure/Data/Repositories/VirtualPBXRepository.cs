using Microsoft.EntityFrameworkCore;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;
using ViaGuard.Infrastructure.Data;

namespace ViaGuard.Infrastructure.Data.Repositories;

public class VirtualPBXRepository : IVirtualPBXRepository
{
    private readonly ViaGuardDbContext _db;

    public VirtualPBXRepository(ViaGuardDbContext db) => _db = db;

    public async Task<IReadOnlyList<VirtualPBXEntity>> GetAllAsync(CancellationToken ct = default)
    {
        return await _db.VirtualPBXs.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct).ConfigureAwait(false);
    }

    public async Task<VirtualPBXEntity?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.VirtualPBXs.FindAsync(new object[] { id }, ct).ConfigureAwait(false);
    }

    public async Task<VirtualPBXEntity> AddAsync(VirtualPBXEntity entity, CancellationToken ct = default)
    {
        entity.CreateTime = DateTime.UtcNow;
        _db.VirtualPBXs.Add(entity);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return entity;
    }

    public async Task UpdateAsync(VirtualPBXEntity entity, CancellationToken ct = default)
    {
        var existing = await _db.VirtualPBXs.FirstOrDefaultAsync(x => x.Id == entity.Id, ct).ConfigureAwait(false);
        if (existing == null) return;
        existing.Host = entity.Host;
        existing.Username = entity.Username;
        existing.Password = entity.Password;
        existing.ExternalNumber = entity.ExternalNumber;
        existing.IsActive = entity.IsActive;
        existing.ConnectionType = entity.ConnectionType;
        existing.TrunkName = entity.TrunkName;
        existing.OutboundContext = entity.OutboundContext;
        existing.SipDomain = entity.SipDomain;
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.VirtualPBXs.FindAsync(new object[] { id }, ct).ConfigureAwait(false);
        if (entity != null)
        {
            _db.VirtualPBXs.Remove(entity);
            await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }
}
