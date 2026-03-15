using Microsoft.Extensions.Options;
using ViaGuard.Core;
using ViaGuard.Core.Interfaces;

namespace ViaGuard.Services;

/// <summary>
/// Asterisk DIAL komutunda CallerID'yi sistem numarası (0850) ile maskeleyen servis.
/// </summary>
public class MaskingService : IMaskingService
{
    private readonly ViaGuardOptions _options;

    public MaskingService(IOptions<ViaGuardOptions> options)
    {
        _options = options.Value;
    }

    public string SystemNumber => _options.SystemNumber;

    public string BuildDialCommand(string targetNumber, string? callerIdOverride = null)
    {
        var callerId = callerIdOverride ?? SystemNumber;
        return $"DIAL {targetNumber}@from-internal,30,C({callerId})";
    }
}
