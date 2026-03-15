using ViaGuard.Core.Models;

namespace ViaGuard.Core.Interfaces;

public interface IVirtualPBXService
{
    Task<IReadOnlyList<VirtualPBXDto>> GetAllAsync(CancellationToken ct = default);
    Task<VirtualPBXDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<VirtualPBXDto> CreateAsync(VirtualPBXCreateDto dto, CancellationToken ct = default);
    Task UpdateAsync(int id, VirtualPBXUpdateDto dto, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
