using System.Security.Cryptography;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;

namespace ViaGuard.Services;

/// <summary>
/// Proje anahtarları — via_ProjectSettings tek satır (Agi_ApiKey, Project_ApiKey, Project_SecretKey).
/// </summary>
public class ProjectSettingsService : IProjectSettingsService
{
    private readonly IProjectSettingsRepository _repository;

    public ProjectSettingsService(IProjectSettingsRepository repository)
    {
        _repository = repository;
    }

    public async Task<ProjectKeysDto> GetKeysAsync(CancellationToken ct = default)
    {
        var row = await _repository.GetProjectKeysRowAsync(ct).ConfigureAwait(false);
        return new ProjectKeysDto(
            row?.Agi_ApiKey,
            row?.Project_ApiKey,
            row?.Project_SecretKey
        );
    }

    public async Task SetKeysAsync(ProjectKeysDto keys, CancellationToken ct = default)
    {
        var row = await _repository.GetProjectKeysRowAsync(ct).ConfigureAwait(false);
        var entity = row != null
            ? new ProjectKeysEntity
            {
                Id = row.Id,
                Agi_ApiKey = keys.AgiApiKey ?? string.Empty,
                Project_ApiKey = keys.ProjectApiKey ?? string.Empty,
                Project_SecretKey = keys.ProjectSecretKey ?? string.Empty
            }
            : new ProjectKeysEntity
            {
                Agi_ApiKey = keys.AgiApiKey ?? string.Empty,
                Project_ApiKey = keys.ProjectApiKey ?? string.Empty,
                Project_SecretKey = keys.ProjectSecretKey ?? string.Empty
            };
        await _repository.SetProjectKeysRowAsync(entity, ct).ConfigureAwait(false);
    }

    public async Task<ProjectKeysDto> GenerateKeysAsync(CancellationToken ct = default)
    {
        var dto = new ProjectKeysDto(
            GenerateSecureKey(),
            GenerateSecureKey(),
            GenerateSecureKey()
        );
        await SetKeysAsync(dto, ct).ConfigureAwait(false);
        return dto;
    }

    public async Task<ProjectKeysDto> RegenerateKeyAsync(string field, CancellationToken ct = default)
    {
        var current = await GetKeysAsync(ct).ConfigureAwait(false);
        var agi = string.Equals(field, "agi", StringComparison.OrdinalIgnoreCase) ? GenerateSecureKey() : current.AgiApiKey ?? string.Empty;
        var project = string.Equals(field, "project", StringComparison.OrdinalIgnoreCase) ? GenerateSecureKey() : current.ProjectApiKey ?? string.Empty;
        var secret = string.Equals(field, "secret", StringComparison.OrdinalIgnoreCase) ? GenerateSecureKey() : current.ProjectSecretKey ?? string.Empty;
        var dto = new ProjectKeysDto(agi, project, secret);
        await SetKeysAsync(dto, ct).ConfigureAwait(false);
        return dto;
    }

    public async Task<IReadOnlyList<ProjectSettingItemDto>> GetAllAsync(CancellationToken ct = default)
    {
        var row = await _repository.GetProjectKeysRowAsync(ct).ConfigureAwait(false);
        if (row == null)
            return Array.Empty<ProjectSettingItemDto>();

        var id = row.Id;
        return new[]
        {
            new ProjectSettingItemDto(id, "Agi_ApiKey", row.Agi_ApiKey ?? string.Empty),
            new ProjectSettingItemDto(id, "Project_ApiKey", row.Project_ApiKey ?? string.Empty),
            new ProjectSettingItemDto(id, "Project_SecretKey", row.Project_SecretKey ?? string.Empty)
        };
    }

    private static string GenerateSecureKey()
    {
        var bytes = new byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
