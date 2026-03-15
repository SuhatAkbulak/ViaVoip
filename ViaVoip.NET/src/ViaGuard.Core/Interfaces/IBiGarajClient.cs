using ViaGuard.Core.Models;

namespace ViaGuard.Core.Interfaces;

/// <summary>
/// BiGaraj API: Koordinata göre en yakın çekici listesi.
/// </summary>
public interface IBiGarajClient
{
    Task<IReadOnlyList<TowTruck>> GetNearbyTowTrucksAsync(double latitude, double longitude, CancellationToken cancellationToken = default);
}
