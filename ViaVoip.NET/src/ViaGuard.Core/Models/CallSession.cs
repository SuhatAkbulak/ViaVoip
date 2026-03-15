using System.Collections.Concurrent;

namespace ViaGuard.Core.Models;

/// <summary>
/// Tek bir çağrıya ait session. AudioSocket (ses) ile FastAGI (kontrol) kanalını UUID üzerinden eşleştirir.
/// Ses akışı devam ederken STT metni biriktirilir; lokasyon bulunduğunda AGI uyandırılır.
/// </summary>
public class CallSession
{
    public string SessionId { get; set; } = string.Empty;
    public string? ChannelId { get; set; }
    public string? CallerId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastAudioAt { get; set; }

    /// <summary>STT'den gelen metin parçaları biriktirilir.</summary>
    public string AccumulatedText { get; set; } = string.Empty;

    /// <summary>Eşik üzerinde eşleşen lokasyon (Weaviate).</summary>
    public Location? MatchedLocation { get; set; }

    /// <summary>Seçilen çekici (BiGaraj).</summary>
    public TowTruck? SelectedTowTruck { get; set; }

    /// <summary>Lokasyon bulunduğunda AGI'ye bildirim için kullanılır.</summary>
    public TaskCompletionSource<Location?>? LocationReady { get; set; }

    public CallSessionState State { get; set; } = CallSessionState.Listening;
}

public enum CallSessionState
{
    Listening,
    LocationMatched,
    TowTruckSelected,
    Dialing,
    Completed,
    Failed
}
