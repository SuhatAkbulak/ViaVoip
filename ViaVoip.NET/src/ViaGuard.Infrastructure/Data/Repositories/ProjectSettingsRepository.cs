using Microsoft.EntityFrameworkCore;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;
using ViaGuard.Infrastructure.Data;

namespace ViaGuard.Infrastructure.Data.Repositories;

/// <summary>
/// via_ProjectSettings tablosu — tek satır, üç sütun.
/// </summary>
public class ProjectSettingsRepository : IProjectSettingsRepository
{
    private readonly ViaGuardDbContext _db;

    public ProjectSettingsRepository(ViaGuardDbContext db)
    {
        _db = db;
    }

    public async Task<ProjectKeysEntity?> GetProjectKeysRowAsync(CancellationToken ct = default)
    {
        return await _db.ProjectKeys.AsNoTracking().OrderBy(x => x.Id).FirstOrDefaultAsync(ct).ConfigureAwait(false);
    }

    public async Task SetProjectKeysRowAsync(ProjectKeysEntity row, CancellationToken ct = default)
    {
        var existing = await _db.ProjectKeys.AsNoTracking().OrderBy(x => x.Id).FirstOrDefaultAsync(ct).ConfigureAwait(false);
        if (existing == null)
        {
            _db.ProjectKeys.Add(row);
            await _db.SaveChangesAsync(ct).ConfigureAwait(false);
            return;
        }
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $@"UPDATE via_ProjectSettings SET 
                Agi_ApiKey = {row.Agi_ApiKey ?? ""}, 
                Project_ApiKey = {row.Project_ApiKey ?? ""}, 
                Project_SecretKey = {row.Project_SecretKey ?? ""}
               WHERE Id = {existing.Id}",
            ct).ConfigureAwait(false);
    }
}
