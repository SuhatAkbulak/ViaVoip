using ViaGuard.Core.Models;

namespace ViaGuard.Core.Interfaces;

public interface IPlannedCallRepository
{
    Task<PlannedCallEntity?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<PlannedCallEntity?> GetByCallerNumberAsync(string callerNumber, CancellationToken ct = default);
    Task<IReadOnlyList<PlannedCallEntity>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<PlannedCallEntity>> GetUnusedAsync(CancellationToken ct = default);
    Task<PlannedCallEntity> AddAsync(PlannedCallEntity entity, CancellationToken ct = default);
    Task UpdateAsync(PlannedCallEntity entity, CancellationToken ct = default);
    Task MarkAsUsedAsync(int id, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    /// <summary>Süresi geçmiş (ExpireAt &lt; now) kayıtları siler. Silinen adedi döner.</summary>
    Task<int> DeleteExpiredAsync(CancellationToken ct = default);
    /// <summary>Tüm planlanmış çağrı kayıtlarını siler. Silinen adedi döner.</summary>
    Task<int> DeleteAllAsync(CancellationToken ct = default);
}
