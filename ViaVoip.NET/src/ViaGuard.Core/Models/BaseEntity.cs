namespace ViaGuard.Core.Models;

/// <summary>
/// SQL Server (Entity Framework) entity'leri için temel sınıf.
/// Tüm tablolarda Id, CreatedAt, UpdatedAt alanları olacak.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
