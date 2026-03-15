namespace ViaGuard.Core.Interfaces;

/// <summary>
/// Vosk STT (Speech-to-Text) WebSocket servisi. Ham ses paketlerini metne çevirir.
/// </summary>
public interface IVoskService
{
    Task ConnectAsync(CancellationToken cancellationToken = default);
    Task SendAudioAsync(string sessionId, ReadOnlyMemory<byte> audioPayload, CancellationToken cancellationToken = default);
    Task<string?> GetPartialResultAsync(string sessionId, CancellationToken cancellationToken = default);
    Task DisconnectSessionAsync(string sessionId, CancellationToken cancellationToken = default);
}
