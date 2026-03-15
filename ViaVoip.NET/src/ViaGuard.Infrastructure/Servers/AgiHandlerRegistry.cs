using System.Collections.Concurrent;
using ViaGuard.Core.Interfaces;

namespace ViaGuard.Infrastructure.Servers;

/// <summary>
/// agi-name → IAgiHandler eşlemesi. Birden fazla AGI handler kayıt edilebilir.
/// </summary>
public class AgiHandlerRegistry
{
    private readonly ConcurrentDictionary<string, IAgiHandler> _handlers = new(StringComparer.OrdinalIgnoreCase);

    public AgiHandlerRegistry(IEnumerable<IAgiHandler> handlers)
    {
        foreach (var h in handlers)
            _handlers[h.ScriptName] = h;
    }

    /// <summary>Handler kaydeder. ScriptName anahtar olarak kullanılır.</summary>
    public void Register(IAgiHandler handler)
    {
        _handlers[handler.ScriptName] = handler;
    }

    /// <summary>Script adına göre handler döner.</summary>
    public IAgiHandler? GetHandler(string scriptName)
    {
        return _handlers.TryGetValue(scriptName.Trim(), out var h) ? h : null;
    }

    /// <summary>Kayıtlı tüm script adlarını döner.</summary>
    public IReadOnlyCollection<string> RegisteredScripts => _handlers.Keys.ToList();
}
