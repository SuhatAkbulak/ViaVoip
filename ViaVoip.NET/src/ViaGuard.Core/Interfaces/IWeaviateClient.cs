using ViaGuard.Core.Models;

namespace ViaGuard.Core.Interfaces;

/// <summary>
/// Weaviate vektör/lokasyon araması (list/add UI kaldırıldı).
/// </summary>
public interface IWeaviateClient
{
    Task<IReadOnlyList<Location>> SearchLocationsAsync(string query, double minScore = 0.9, CancellationToken cancellationToken = default);
}
