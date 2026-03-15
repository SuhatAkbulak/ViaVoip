namespace ViaGuard.Core.Models;

/// <summary>
/// AGI'ye yapılan tek bir bağlantı kaydı. /api/agi/recent ile "çağrı AGI'ye ulaştı mı?" kontrolü için kullanılır.
/// </summary>
public record AgiConnectionInfo(
    DateTime ConnectedAt,
    string Channel,
    string? CallerId,
    string ScriptName,
    string? UniqueId
);
