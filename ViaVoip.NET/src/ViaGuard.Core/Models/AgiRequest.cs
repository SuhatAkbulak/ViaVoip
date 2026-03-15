namespace ViaGuard.Core.Models;

/// <summary>
/// Asterisk AGI başlangıç değişkenleri. Her bağlantıda Asterisk bu alanları gönderir.
/// </summary>
public class AgiRequest
{
    /// <summary>Tam AGI URL (agi://host:port/script). Script adı için <see cref="ScriptName"/> kullan.</summary>
    public string? AgiRequestUrl { get; set; }

    /// <summary>Kanal adı (örn. PJSIP/xxx-00000001).</summary>
    public string? AgiChannel { get; set; }

    /// <summary>Dil.</summary>
    public string? AgiLanguage { get; set; }

    /// <summary>Kanal tipi (PJSIP, SIP vb.).</summary>
    public string? AgiType { get; set; }

    /// <summary>Benzersiz kanal ID.</summary>
    public string? AgiUniqueId { get; set; }

    /// <summary>Asterisk sürümü.</summary>
    public string? AgiVersion { get; set; }

    /// <summary>Çağıran numara (örn. 905321234567).</summary>
    public string? AgiCallerId { get; set; }

    /// <summary>Çağıran isim.</summary>
    public string? AgiCallerIdName { get; set; }

    /// <summary>Çevrilen numara (DNIS).</summary>
    public string? AgiDnid { get; set; }

    /// <summary>Dialplan context.</summary>
    public string? AgiContext { get; set; }

    /// <summary>Extension.</summary>
    public string? AgiExtension { get; set; }

    /// <summary>Priority.</summary>
    public string? AgiPriority { get; set; }

    /// <summary>AGI URL path'inden alınan script adı (örn. masked, kvkk).</summary>
    public string ScriptName { get; set; } = "";

    /// <summary>Ek argümanlar (AGI script adından sonra gelen parametreler).</summary>
    public IReadOnlyDictionary<string, string> Args { get; set; } = new Dictionary<string, string>();
}
