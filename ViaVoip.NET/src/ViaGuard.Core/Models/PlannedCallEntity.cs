using System.ComponentModel.DataAnnotations.Schema;

namespace ViaGuard.Core.Models;

/// <summary>
/// PlannedCall tablosu — "bu numara şu numarayı arayacak" kaydı. İlk API isteği ile oluşturulur, çağrı gerçekleşince IsUsed işaretlenir.
/// </summary>
public class PlannedCallEntity
{
    [Column("Id")]
    public int Id { get; set; }

    [Column("SipTrunk")]
    public string? SipTrunk { get; set; }

    [Column("SipID")]
    public int? SipID { get; set; }

    [Column("CallerNumber")]
    public string? CallerNumber { get; set; }

    [Column("TargetNumber")]
    public string? TargetNumber { get; set; }

    [Column("CreatedAt")]
    public DateTime? CreatedAt { get; set; }

    [Column("ExpireAt")]
    public DateTime? ExpireAt { get; set; }

    [Column("IsUsed")]
    public bool IsUsed { get; set; }
}
