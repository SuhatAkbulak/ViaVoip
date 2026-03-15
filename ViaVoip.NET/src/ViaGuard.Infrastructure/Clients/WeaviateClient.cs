using Microsoft.Extensions.Options;
using ViaGuard.Core;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;

namespace ViaGuard.Infrastructure.Clients;

/// <summary>
/// Weaviate REST API: vektör/lokasyon araması (list/add kaldırıldı).
/// </summary>
public class WeaviateClient : IWeaviateClient
{
    public WeaviateClient(HttpClient http, IOptions<ViaGuardOptions> options)
    {
        _ = http;
        _ = options;
    }

    public Task<IReadOnlyList<Location>> SearchLocationsAsync(string query, double minScore = 0.9, CancellationToken cancellationToken = default)
    {
        // TODO: GraphQL veya vector search. Şimdilik boş.
        _ = minScore;
        _ = cancellationToken;
        return Task.FromResult<IReadOnlyList<Location>>(Array.Empty<Location>());
    }
}
