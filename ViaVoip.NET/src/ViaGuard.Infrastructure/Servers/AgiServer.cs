using System.IO;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ViaGuard.Core;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;

namespace ViaGuard.Infrastructure.Servers;

/// <summary>
/// Remote AGI (FastAGI) TCP sunucusu. Port 4574 (veya config AgiPort) dinler, gelen bağlantıları script adına göre handler'a yönlendirir.
/// </summary>
public class AgiServer : BackgroundService
{
    private readonly ILogger<AgiServer> _logger;
    private readonly AgiHandlerRegistry _registry;
    private readonly IRecentAgiConnectionStore _recentConnections;
    private readonly int _port;

    public AgiServer(
        ILogger<AgiServer> logger,
        AgiHandlerRegistry registry,
        IRecentAgiConnectionStore recentConnections,
        IOptions<ViaGuardOptions> options)
    {
        _logger = logger;
        _registry = registry;
        _recentConnections = recentConnections;
        _port = options.Value.AgiPort;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        TcpListener listener;
        try
        {
            listener = new TcpListener(IPAddress.Any, _port);
            listener.Start();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[AGI] Port {Port} dinlenemiyor (kullanımda veya yetki yok).", _port);
            return;
        }

        _logger.LogInformation("[AGI] *** Dinleme başladı: 0.0.0.0:{Port} *** Bore ile: bore local {Port} --to bore.pub", _port, _port);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var client = await listener.AcceptTcpClientAsync(stoppingToken).ConfigureAwait(false);
                var remote = client.Client.RemoteEndPoint?.ToString() ?? "?";
                _logger.LogInformation("[AGI] *** TCP BAĞLANTISI GELDİ *** uzak={Remote}", remote);
                _ = Task.Run(() => HandleConnectionAsync(client, stoppingToken), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[AGI] Bağlantı kabul hatası");
            }
        }

        listener.Stop();
    }

    private async Task HandleConnectionAsync(TcpClient client, CancellationToken ct)
    {
        NetworkStream? stream = null;
        try
        {
            using (client)
            {
                stream = client.GetStream();
                _logger.LogInformation("[AGI] Yeni TCP bağlantısı alındı, istek okunuyor...");
                var req = await AgiSession.ReadRequestAsync(stream, _logger, ct).ConfigureAwait(false);
                _logger.LogInformation("[AGI] Tetiklendi: script={Script}, channel={Channel}, caller={Caller}",
                    req.ScriptName, req.AgiChannel ?? "(boş)", req.AgiCallerId ?? "(boş)");
                _logger.LogDebug("[AGI] Bağlantı: script={Script}, channel={Channel}, caller={Caller}",
                    req.ScriptName, req.AgiChannel ?? "(boş)", req.AgiCallerId ?? "(boş)");

                _recentConnections.Add(new AgiConnectionInfo(
                    DateTime.UtcNow,
                    req.AgiChannel ?? "",
                    req.AgiCallerId,
                    req.ScriptName,
                    req.AgiUniqueId));

                var handler = _registry.GetHandler(req.ScriptName);
                if (handler == null)
                {
                    _logger.LogWarning("[AGI] Bilinmeyen script: {Script}", req.ScriptName);
                    return;
                }

                var session = new AgiSession(stream, _logger);
                try
                {
                    await handler.HandleAsync(req, session, ct).ConfigureAwait(false);
                }
                finally
                {
                    await session.DisposeAsync().ConfigureAwait(false);
                }
            }
        }
        catch (IOException ex)
        {
            _logger.LogWarning("[AGI] Bağlantı kapandı/okuma hatası: {Message}", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[AGI] Oturum hatası");
        }
    }
}
