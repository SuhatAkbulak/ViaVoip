using Microsoft.Extensions.Options;
using ViaGuard.Core;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;

namespace ViaGuard.Infrastructure.Clients;

/// <summary>
/// BiGaraj API: koordinata göre en yakın çekici listesi (stub — gerçek HTTP entegrasyonu sonra eklenecek).
/// </summary>
public class BiGarajClient : IBiGarajClient
{
    private readonly BiGarajOptions _options;

    public BiGarajClient(IOptions<ViaGuardOptions> options)
    {
        _options = options.Value.BiGaraj;
    }

    public Task<IReadOnlyList<TowTruck>> GetNearbyTowTrucksAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        // TODO: BiGaraj API çağrısı. Şimdilik boş liste.
        _ = _options.BaseUrl;
        return Task.FromResult<IReadOnlyList<TowTruck>>(Array.Empty<TowTruck>());
    }
}
