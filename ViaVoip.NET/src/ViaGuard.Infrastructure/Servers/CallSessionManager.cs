using System.Collections.Concurrent;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;

namespace ViaGuard.Infrastructure.Servers;

/// <summary>
/// UUID üzerinden AudioSocket sesi ile FastAGI komutlarını eşleştiren merkezi state yöneticisi.
/// </summary>
public class CallSessionManager : ICallSessionManager
{
    private readonly ConcurrentDictionary<string, CallSession> _sessions = new();

    public CallSession GetOrCreate(string sessionId)
    {
        return _sessions.GetOrAdd(sessionId, _ => new CallSession { SessionId = sessionId });
    }

    public bool TryGet(string sessionId, out CallSession? session) =>
        _sessions.TryGetValue(sessionId, out session);

    public void AppendText(string sessionId, string text)
    {
        if (_sessions.TryGetValue(sessionId, out var session))
        {
            session.AccumulatedText = string.Concat(session.AccumulatedText, " ", text).Trim();
            session.LastAudioAt = DateTime.UtcNow;
        }
    }

    public void SetLocation(string sessionId, Location location)
    {
        if (_sessions.TryGetValue(sessionId, out var session))
        {
            session.MatchedLocation = location;
            session.State = CallSessionState.LocationMatched;
            session.LocationReady?.TrySetResult(location);
        }
    }

    public void SetTowTruck(string sessionId, TowTruck towTruck)
    {
        if (_sessions.TryGetValue(sessionId, out var session))
        {
            session.SelectedTowTruck = towTruck;
            session.State = CallSessionState.TowTruckSelected;
        }
    }

    public void Remove(string sessionId) => _sessions.TryRemove(sessionId, out _);

    public IReadOnlyDictionary<string, CallSession> Snapshot() =>
        new Dictionary<string, CallSession>(_sessions);
}
