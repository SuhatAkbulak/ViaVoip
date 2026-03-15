using System.ComponentModel.DataAnnotations.Schema;

namespace ViaGuard.Core.Models;

/// <summary>
/// via_ProjectSettings tablosu — tek satır: sadece API keys. Weaviate ayarları WeaviateDbs tablosunda.
/// </summary>
public class ProjectKeysEntity
{
    [Column("Id")]
    public int Id { get; set; }

    [Column("Agi_ApiKey")]
    public string? Agi_ApiKey { get; set; }
    [Column("Project_ApiKey")]
    public string? Project_ApiKey { get; set; }
    [Column("Project_SecretKey")]
    public string? Project_SecretKey { get; set; }
}
