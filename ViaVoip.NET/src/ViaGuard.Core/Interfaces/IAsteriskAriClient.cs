namespace ViaGuard.Core.Interfaces;

/// <summary>
/// Asterisk ARI (REST Interface) istemcisi. HttpClient ile POST /channels (originate).
/// RestSharp/Arke.ARI yerine native HTTP kullanılıyor.
/// </summary>
public interface IAsteriskAriClient
{
    /// <summary>
    /// Belirli bir santral (VirtualPBX) üzerinden yeni bir çağrı başlatır (originate).
    /// Örnek endpoint: PJSIP/401 veya Local/402@context
    /// </summary>
    Task OriginateAsync(
        int pbxId,
        string endpoint,
        string extension,
        string callerId,
        int timeoutMs = 30000,
        string? app = null);

    /// <summary>
    /// Masking için iki numarayı belirli bir santral üzerinden arayıp bağlayacak çağrıları başlatır.
    /// Gerçek bridge/masking Asterisk dialplan / AGI tarafında yapılır.
    /// </summary>
    Task StartMaskedCallAsync(
        int pbxId,
        string firstNumber,
        string secondNumber,
        int timeoutMs = 30000,
        string? app = null);
}
