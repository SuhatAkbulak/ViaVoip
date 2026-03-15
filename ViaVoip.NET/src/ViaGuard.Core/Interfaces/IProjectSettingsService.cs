using ViaGuard.Core.Models;

namespace ViaGuard.Core.Interfaces;

/// <summary>
/// Proje anahtarları (via_ProjectSettings: Agi_ApiKey, Project_ApiKey, Project_SecretKey).
/// </summary>
public interface IProjectSettingsService
{
    Task<ProjectKeysDto> GetKeysAsync(CancellationToken ct = default);
    Task SetKeysAsync(ProjectKeysDto keys, CancellationToken ct = default);
    Task<ProjectKeysDto> GenerateKeysAsync(CancellationToken ct = default);
    /// <summary>Regenerate a single key (field: agi | project | secret); returns full keys.</summary>
    Task<ProjectKeysDto> RegenerateKeyAsync(string field, CancellationToken ct = default);
    Task<IReadOnlyList<ProjectSettingItemDto>> GetAllAsync(CancellationToken ct = default);
}
