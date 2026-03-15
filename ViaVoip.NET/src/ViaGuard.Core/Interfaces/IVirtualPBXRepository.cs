using ViaGuard.Core.Models;

namespace ViaGuard.Core.Interfaces;

public interface IVirtualPBXRepository
{
    Task<IReadOnlyList<VirtualPBXEntity>> GetAllAsync(CancellationToken ct = default);
    Task<VirtualPBXEntity?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<VirtualPBXEntity> AddAsync(VirtualPBXEntity entity, CancellationToken ct = default);
    Task UpdateAsync(VirtualPBXEntity entity, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
