using ViaGuard.Core.Models;

namespace ViaGuard.Core.Interfaces;

/// <summary>
/// via_ProjectSettings (tek satır: Agi_ApiKey, Project_ApiKey, Project_SecretKey) veri erişimi.
/// </summary>
public interface IProjectSettingsRepository
{
    Task<ProjectKeysEntity?> GetProjectKeysRowAsync(CancellationToken ct = default);
    Task SetProjectKeysRowAsync(ProjectKeysEntity row, CancellationToken ct = default);
}
