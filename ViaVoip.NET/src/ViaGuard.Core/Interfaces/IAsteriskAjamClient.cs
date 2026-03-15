namespace ViaGuard.Core.Interfaces;

/// <summary>
/// Asterisk AMI (Manager Interface) istemcisi. MikoPBX için port 5038 üzerinden TCP.
/// </summary>
public interface IAsteriskAjamClient
{
    Task OriginateAsync(int pbxId, string endpoint, string extension, string callerId, int timeoutMs = 30000, string? app = null);
    Task StartMaskedCallAsync(int pbxId, string firstNumber, string secondNumber, int timeoutMs = 30000, string? app = null);
}
