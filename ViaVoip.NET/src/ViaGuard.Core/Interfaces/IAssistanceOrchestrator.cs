using ViaGuard.Core.Models;

namespace ViaGuard.Core.Interfaces;

/// <summary>
/// Tüm servisleri koordine eden orkestratör. STT → Weaviate (Geo) → BiGaraj (Provider) → Masking akışını yönetir.
/// </summary>
public interface IAssistanceOrchestrator
{
    Task OnTranscriptUpdateAsync(string sessionId, string partialText, CancellationToken cancellationToken = default);
    Task<Location?> ResolveLocationFromTextAsync(string text, double minScore = 0.9, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TowTruck>> FindTowTrucksAsync(double latitude, double longitude, CancellationToken cancellationToken = default);
    Task<bool> RequestMaskedDialAsync(string sessionId, string targetNumber, CancellationToken cancellationToken = default);
}
