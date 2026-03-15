using System.Text.Json.Serialization;

namespace ViaGuard.Core.Models;

/// <summary>
/// DB'de (via_ProjectSettings) saklanan proje anahtarları için key isimleri ve DTO.
/// </summary>
public static class ProjectSettingKeys
{
    public const string AgiApiKey = "AgiApiKey";
    public const string ProjectApiKey = "ProjectApiKey";
    public const string ProjectSecretKey = "ProjectSecretKey";
}

public record ProjectKeysDto(
    string? AgiApiKey,
    string? ProjectApiKey,
    string? ProjectSecretKey
);

/// <summary>Liste için tek ayar satırı (UI "Tüm ayarlar").</summary>
public record ProjectSettingItemDto(int Id, string Key, string Value);

/// <summary>Weaviate ayarları (DB: Weaviate_Host, Weaviate_Port, Weaviate_ApiKey, Weaviate_MainVectorType).</summary>
/// <remarks>JsonPropertyName ile frontend camelCase (host, port, apiKey, mainVectorType) eşleşir.</remarks>
public record WeaviateSettingsDto(
    [property: JsonPropertyName("host")] string? Host,
    [property: JsonPropertyName("port")] int? Port,
    [property: JsonPropertyName("apiKey")] string? ApiKey,
    [property: JsonPropertyName("mainVectorType")] string? MainVectorType
);
