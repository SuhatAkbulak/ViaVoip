using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;

namespace ViaGuard.Services;

/// <summary>
/// Tüm servisleri koordine eden orkestratör: STT → Weaviate (Geo) → BiGaraj → Masking.
/// </summary>
public class AssistanceOrchestrator : IAssistanceOrchestrator
{
    private readonly ICallSessionManager _sessionManager;
    private readonly IWeaviateClient _weaviate;
    private readonly IBiGarajClient _biGaraj;
    private readonly IMaskingService _masking;

    public AssistanceOrchestrator(
        ICallSessionManager sessionManager,
        IWeaviateClient weaviate,
        IBiGarajClient biGaraj,
        IMaskingService masking)
    {
        _sessionManager = sessionManager;
        _weaviate = weaviate;
        _biGaraj = biGaraj;
        _masking = masking;
    }

    public async Task OnTranscriptUpdateAsync(string sessionId, string partialText, CancellationToken cancellationToken = default)
    {
        _sessionManager.AppendText(sessionId, partialText);
        var location = await ResolveLocationFromTextAsync(partialText, 0.9, cancellationToken).ConfigureAwait(false);
        if (location != null)
            _sessionManager.SetLocation(sessionId, location);
    }

    public async Task<Location?> ResolveLocationFromTextAsync(string text, double minScore = 0.9, CancellationToken cancellationToken = default)
    {
        var results = await _weaviate.SearchLocationsAsync(text, minScore, cancellationToken).ConfigureAwait(false);
        return results.FirstOrDefault();
    }

    public async Task<IReadOnlyList<TowTruck>> FindTowTrucksAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        return await _biGaraj.GetNearbyTowTrucksAsync(latitude, longitude, cancellationToken).ConfigureAwait(false);
    }

    public Task<bool> RequestMaskedDialAsync(string sessionId, string targetNumber, CancellationToken cancellationToken = default)
    {
        if (!_sessionManager.TryGet(sessionId, out var session) || session == null)
            return Task.FromResult(false);
        var dialCommand = _masking.BuildDialCommand(targetNumber);
        // TODO: AGI kanalına DIAL komutunu gönderme (FastAGI tarafında)
        _ = dialCommand;
        session.State = CallSessionState.Dialing;
        return Task.FromResult(true);
    }
}
