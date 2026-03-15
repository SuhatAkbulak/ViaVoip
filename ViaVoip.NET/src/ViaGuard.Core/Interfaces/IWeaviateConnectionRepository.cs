using ViaGuard.Core.Models;

namespace ViaGuard.Core.Interfaces;

public interface IWeaviateConnectionRepository
{
    Task<IReadOnlyList<WeaviateConnectionEntity>> GetAllAsync(CancellationToken ct = default);
    Task<WeaviateConnectionEntity?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<WeaviateConnectionEntity> AddAsync(WeaviateConnectionEntity entity, CancellationToken ct = default);
}
