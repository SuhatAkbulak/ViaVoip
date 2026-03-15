using ViaGuard.Core.Models;

namespace ViaGuard.Core.Interfaces;

/// <summary>
/// AGI script handler. Her agi-name (masked, kvkk vb.) için ayrı implementasyon.
/// </summary>
public interface IAgiHandler
{
    /// <summary>Handler'ın tanımlandığı script adı (örn. "masked", "kvkk").</summary>
    string ScriptName { get; }

    /// <summary>AGI oturumunu işler: KVKK, log, Dial vb.</summary>
    Task HandleAsync(AgiRequest request, IAgiChannel channel, CancellationToken ct = default);
}
