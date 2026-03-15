namespace ViaGuard.Core.Interfaces;

/// <summary>
/// Asterisk DIAL komutunda CallerID'yi sistem numarası (0850) ile maskeleyen servis.
/// Müşteri ve çekici birbirinin gerçek numarasını görmez.
/// </summary>
public interface IMaskingService
{
    string SystemNumber { get; }
    string BuildDialCommand(string targetNumber, string? callerIdOverride = null);
}
