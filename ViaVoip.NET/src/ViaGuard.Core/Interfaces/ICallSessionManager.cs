using ViaGuard.Core.Models;

namespace ViaGuard.Core.Interfaces;

/// <summary>
/// Tüm sistemin merkezi state yöneticisi. UUID üzerinden AudioSocket sesi ile FastAGI komutlarını eşleştirir.
/// </summary>
public interface ICallSessionManager
{
    CallSession GetOrCreate(string sessionId);
    bool TryGet(string sessionId, out CallSession? session);
    void AppendText(string sessionId, string text);
    void SetLocation(string sessionId, Location location);
    void SetTowTruck(string sessionId, TowTruck towTruck);
    void Remove(string sessionId);
    IReadOnlyDictionary<string, CallSession> Snapshot();
}
