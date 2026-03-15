namespace ViaGuard.Core.Models;

/// <summary>
/// Proje ayarları (key-value). Tablo: via_ProjectSettings
/// </summary>
public class ProjectSettings : BaseEntity
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Description { get; set; }
}
