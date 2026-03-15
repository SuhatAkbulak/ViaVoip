using System.IO;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ViaGuard.Core;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;

namespace ViaGuard.Infrastructure.Handlers;

/// <summary>
/// Varsayılan AGI handler. "default" script için.
/// 1. kişi açtığında önce Answer, sonra KVKK anonsu (veya beep) çalar; ardından dialplan Dial ile 2. numarayı bağlar.
/// </summary>
public class DefaultAgiHandler : IAgiHandler
{
    private readonly ILogger<DefaultAgiHandler> _logger;
    private readonly ViaGuardOptions _options;

    public DefaultAgiHandler(ILogger<DefaultAgiHandler> logger, IOptions<ViaGuardOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public string ScriptName => "default";

    public async Task HandleAsync(AgiRequest request, IAgiChannel channel, CancellationToken ct = default)
    {
        _logger.LogInformation("[AGI/default] Çağrı: caller={Caller}, channel={Channel}",
            request.AgiCallerId ?? "(yok)", request.AgiChannel ?? "(yok)");

        try
        {
            // Originate kanalı 1. kişi açınca zaten answered; Answer() bazı PBX'te sesi keser, atlıyoruz.
            // Önce 1 sn sessizlik (ses yolu açılsın); sonuçları logluyoruz.
            var sil = await channel.ExecAsync("Playback", "silence/1", ct).ConfigureAwait(false);
            _logger.LogInformation("[AGI/default] Playback(silence/1) result={Code} data={Data}", sil.ResultCode, sil.ResultData ?? "");
            var b1 = await channel.ExecAsync("Playback", "beep", ct).ConfigureAwait(false);
            var b2 = await channel.ExecAsync("Playback", "beep", ct).ConfigureAwait(false);
            _logger.LogInformation("[AGI/default] Beep result={R1},{R2} (0=ok)", b1.ResultCode, b2.ResultCode);

            var kvkkSound = _options.AgiKvkkSound?.Trim();
            if (!string.IsNullOrEmpty(kvkkSound))
            {
                var kvkk = await channel.StreamFileAsync(kvkkSound, "", ct).ConfigureAwait(false);
                _logger.LogInformation("[AGI/default] KVKK {File} result={Code}", kvkkSound, kvkk.ResultCode);
            }
        }
        catch (IOException)
        {
            _logger.LogDebug("[AGI/default] PBX bağlantıyı kapattı, çıkılıyor.");
        }
        // Hangup yok: dialplan s,2 Set, s,3 Dial ile ikinci numarayı arayıp bağlayacak
    }
}
