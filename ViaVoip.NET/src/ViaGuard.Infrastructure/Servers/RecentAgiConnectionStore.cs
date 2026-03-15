using System.Collections.Concurrent;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;

namespace ViaGuard.Infrastructure.Servers;

/// <summary>
/// Son N AGI bağlantısını bellekte tutar. GET /api/agi/recent ile sorgulanır.
/// </summary>
public class RecentAgiConnectionStore : IRecentAgiConnectionStore
{
    private const int DefaultMaxItems = 100;
    private readonly ConcurrentQueue<AgiConnectionInfo> _queue = new();
    private readonly int _maxItems;

    public RecentAgiConnectionStore(int maxItems = DefaultMaxItems)
    {
        _maxItems = maxItems;
    }

    public void Add(AgiConnectionInfo info)
    {
        _queue.Enqueue(info);
        while (_queue.Count > _maxItems && _queue.TryDequeue(out _)) { }
    }

    public IReadOnlyList<AgiConnectionInfo> GetRecent(int? lastSeconds = null, int limit = 50)
    {
        var list = _queue.ToArray();
        var cutoff = lastSeconds.HasValue ? DateTime.UtcNow.AddSeconds(-lastSeconds.Value) : (DateTime?)null;
        var filtered = cutoff.HasValue
            ? list.Where(x => x.ConnectedAt >= cutoff.Value).ToArray()
            : list;
        return filtered
            .OrderByDescending(x => x.ConnectedAt)
            .Take(Math.Min(limit, 100))
            .ToList();
    }
}
