using ViaGuard.Core.Models;

namespace ViaGuard.Core.Interfaces;

/// <summary>
/// Son AGI bağlantılarını tutar. POST /api/calls/masked sonrası AGI'ye bağlanılıp bağlanılmadığını anlamak için GET /api/agi/recent kullanılır.
/// </summary>
public interface IRecentAgiConnectionStore
{
    /// <summary>Yeni bir AGI bağlantısı eklendiğinde çağrılır.</summary>
    void Add(AgiConnectionInfo info);

    /// <summary>Son bağlantıları döner. lastSeconds verilirse sadece o süre içindekiler, limit ile en fazla N adet.</summary>
    IReadOnlyList<AgiConnectionInfo> GetRecent(int? lastSeconds = null, int limit = 50);
}
