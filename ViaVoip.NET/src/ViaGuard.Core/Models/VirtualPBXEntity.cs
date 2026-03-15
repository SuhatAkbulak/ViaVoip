using System.ComponentModel.DataAnnotations.Schema;

namespace ViaGuard.Core.Models;

/// <summary>
/// VirtualPBXs tablosu — birden fazla santral (host, username, password, externalNumber, isActive).
/// </summary>
public class VirtualPBXEntity
{
    [Column("Id")]
    public int Id { get; set; }

    [Column("host")]
    public string? Host { get; set; }

    [Column("username")]
    public string? Username { get; set; }

    [Column("password")]
    public string? Password { get; set; }

    /// <summary>Dış dünyaya görünen numara (masking için 0850 vb.).</summary>
    [Column("externalNumber")]
    public string? ExternalNumber { get; set; }

    [Column("isActive")]
    public int IsActive { get; set; }

    /// <summary>Bağlantı türü: "Ari" (varsayılan) veya "Ajam" (MikoPBX).</summary>
    [Column("ConnectionType")]
    public string? ConnectionType { get; set; }

    /// <summary>Dış hat trunk adı (örn. SIP-TRUNK-xxx). AJAM'da PJSIP/trunk/num için.</summary>
    [Column("TrunkName")]
    public string? TrunkName { get; set; }

    /// <summary>Doluysa dış arama Local/num@OutboundContext ile dialplan üzerinden yapılır (MikoPBX from-internal gibi).</summary>
    [Column("OutboundContext")]
    public string? OutboundContext { get; set; }

    /// <summary>Doluysa PJSIP channel = trunk/sip:num@SipDomain, Application=Dial, Data=PJSIP/num@trunk (NETGSM: sip.netgsm.com.tr).</summary>
    [Column("SipDomain")]
    public string? SipDomain { get; set; }

    [Column("CreateTime")]
    public DateTime? CreateTime { get; set; }
}
