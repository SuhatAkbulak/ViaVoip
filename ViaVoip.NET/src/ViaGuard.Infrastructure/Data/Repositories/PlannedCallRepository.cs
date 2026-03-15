using Microsoft.EntityFrameworkCore;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;
using ViaGuard.Infrastructure.Data;

namespace ViaGuard.Infrastructure.Data.Repositories;

public class PlannedCallRepository : IPlannedCallRepository
{
    private readonly ViaGuardDbContext _db;

    public PlannedCallRepository(ViaGuardDbContext db) => _db = db;

    public async Task<PlannedCallEntity?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.PlannedCalls.FindAsync(new object[] { id }, ct).ConfigureAwait(false);
    }

    public async Task<PlannedCallEntity?> GetByCallerNumberAsync(string callerNumber, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(callerNumber)) return null;
        var normalized = callerNumber.Trim();
        return await _db.PlannedCalls
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(x => x.CallerNumber == normalized, ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<PlannedCallEntity>> GetAllAsync(CancellationToken ct = default)
    {
        return await _db.PlannedCalls
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<PlannedCallEntity>> GetUnusedAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return await _db.PlannedCalls
            .AsNoTracking()
            .Where(x => !x.IsUsed && (x.ExpireAt == null || x.ExpireAt > now))
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct).ConfigureAwait(false);
    }

    public async Task<PlannedCallEntity> AddAsync(PlannedCallEntity entity, CancellationToken ct = default)
    {
        entity.CreatedAt ??= DateTime.UtcNow;
        _db.PlannedCalls.Add(entity);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return entity;
    }

    public async Task UpdateAsync(PlannedCallEntity entity, CancellationToken ct = default)
    {
        var existing = await _db.PlannedCalls.FirstOrDefaultAsync(x => x.Id == entity.Id, ct).ConfigureAwait(false);
        if (existing == null) return;
        existing.SipTrunk = entity.SipTrunk;
        existing.SipID = entity.SipID;
        existing.CallerNumber = entity.CallerNumber;
        existing.TargetNumber = entity.TargetNumber;
        existing.ExpireAt = entity.ExpireAt;
        existing.IsUsed = entity.IsUsed;
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task MarkAsUsedAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.PlannedCalls.FindAsync(new object[] { id }, ct).ConfigureAwait(false);
        if (entity != null)
        {
            entity.IsUsed = true;
            await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await _db.PlannedCalls
            .Where(x => x.Id == id)
            .ExecuteDeleteAsync(ct).ConfigureAwait(false);
    }

    public async Task<int> DeleteExpiredAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return await _db.PlannedCalls
            .Where(x => x.ExpireAt != null && x.ExpireAt < now)
            .ExecuteDeleteAsync(ct).ConfigureAwait(false);
    }

    public async Task<int> DeleteAllAsync(CancellationToken ct = default)
    {
        return await _db.PlannedCalls.ExecuteDeleteAsync(ct).ConfigureAwait(false);
    }
}
