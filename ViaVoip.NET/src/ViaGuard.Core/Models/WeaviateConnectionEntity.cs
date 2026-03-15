using System.ComponentModel.DataAnnotations.Schema;

namespace ViaGuard.Core.Models;

/// <summary>
/// WeaviateDbs tablosu — birden fazla Vector DB (Weaviate) bağlantısı.
/// </summary>
public class WeaviateConnectionEntity
{
    [Column("Id")]
    public int Id { get; set; }

    [Column("Host")]
    public string? Host { get; set; }

    [Column("Port")]
    public int? Port { get; set; }

    [Column("API_Key")]
    public string? ApiKey { get; set; }

    [Column("Name")]
    public string? Name { get; set; }

    [Column("status")]
    public int? Status { get; set; }
}
