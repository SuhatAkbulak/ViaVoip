using Microsoft.EntityFrameworkCore;
using ViaGuard.Core.Models;

namespace ViaGuard.Infrastructure.Data;

/// <summary>
/// SQL Server Entity Framework DbContext. via_ProjectSettings = tek satır (Agi_ApiKey, Project_ApiKey, Project_SecretKey).
/// </summary>
public class ViaGuardDbContext : DbContext
{
    public ViaGuardDbContext(DbContextOptions<ViaGuardDbContext> options) : base(options) { }

    public DbSet<ProjectKeysEntity> ProjectKeys => Set<ProjectKeysEntity>();
    public DbSet<VirtualPBXEntity> VirtualPBXs => Set<VirtualPBXEntity>();
    public DbSet<PlannedCallEntity> PlannedCalls => Set<PlannedCallEntity>();
    public DbSet<WeaviateConnectionEntity> WeaviateDbs => Set<WeaviateConnectionEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProjectKeysEntity>(e =>
        {
            e.ToTable("via_ProjectSettings");
            e.HasKey(x => x.Id);
            e.Property(x => x.Agi_ApiKey).HasMaxLength(500);
            e.Property(x => x.Project_ApiKey).HasMaxLength(500);
            e.Property(x => x.Project_SecretKey).HasMaxLength(500);
        });

        modelBuilder.Entity<VirtualPBXEntity>(e =>
        {
            e.ToTable("VirtualPBXs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Host).HasMaxLength(50);
            e.Property(x => x.Username).HasMaxLength(50);
            e.Property(x => x.Password).HasMaxLength(50);
            e.Property(x => x.ExternalNumber).HasMaxLength(50);
            e.Property(x => x.IsActive).HasDefaultValue(0);
            e.Property(x => x.ConnectionType).HasMaxLength(16);
            e.Property(x => x.TrunkName).HasMaxLength(64);
            e.Property(x => x.OutboundContext).HasMaxLength(64);
            e.Property(x => x.SipDomain).HasMaxLength(128);
            e.Property(x => x.CreateTime);
        });

        modelBuilder.Entity<PlannedCallEntity>(e =>
        {
            e.ToTable("PlannedCall");
            e.HasKey(x => x.Id);
            e.Property(x => x.SipTrunk).HasMaxLength(60);
            e.Property(x => x.SipID);
            e.Property(x => x.CallerNumber).HasMaxLength(20);
            e.Property(x => x.TargetNumber).HasMaxLength(20);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("getdate()");
            e.Property(x => x.ExpireAt);
            e.Property(x => x.IsUsed).HasDefaultValue(false);
        });

        modelBuilder.Entity<WeaviateConnectionEntity>(e =>
        {
            e.ToTable("WeaviateDbs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Host).HasMaxLength(256);
            e.Property(x => x.Port);
            e.Property(x => x.ApiKey).HasColumnName("API_Key").HasMaxLength(512);
            e.Property(x => x.Name).HasMaxLength(128);
            e.Property(x => x.Status).HasColumnName("status");
        });
    }
}
