using System.Net.Sockets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ViaGuard.Core;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;

namespace ViaGuard.API.Controllers;

/// <summary>
/// AGI (FastAGI) sunucu durumu — port açık mı, son bağlantılar, test.
/// </summary>
[ApiController]
[Route("api/agi")]
[Authorize]
public class AgiController : ControllerBase
{
    private readonly IOptions<ViaGuardOptions> _options;
    private readonly IRecentAgiConnectionStore _recentConnections;

    public AgiController(IOptions<ViaGuardOptions> options, IRecentAgiConnectionStore recentConnections)
    {
        _options = options;
        _recentConnections = recentConnections;
    }

    /// <summary>
    /// AGI portunun (varsayılan 4574) açık olup olmadığını test eder. Port açıksa AGI sunucusu dinliyordur.
    /// </summary>
    /// <response code="200">JSON: ok, port, message</response>
    [HttpGet("status")]
    [ProducesResponseType(typeof(AgiStatusResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AgiStatusResponse>> GetStatus(CancellationToken ct)
    {
        var port = _options.Value.AgiPort;
        var agiUrl = _options.Value.AgiUrl?.Trim();
        var (ok, message) = await TestPortAsync("127.0.0.1", port, ct).ConfigureAwait(false);
        return Ok(new AgiStatusResponse(ok, port, message, agiUrl));
    }

    /// <summary>
    /// Son AGI bağlantılarını döner. POST /api/calls/masked sonrası "çağrı AGI'ye ulaştı mı?" kontrolü için:
    /// arama başlat, 5–30 sn içinde GET /api/agi/recent?lastSeconds=30 çağır; listede yeni kayıt varsa AGI'ye başarıyla bağlanılmış demektir.
    /// </summary>
    /// <param name="lastSeconds">Sadece son N saniyedeki bağlantılar (boşsa tüm kayıtlar, limit ile kırpılır).</param>
    /// <param name="limit">En fazla kaç kayıt (varsayılan 50).</param>
    /// <response code="200">connectedAt, channel, callerId, scriptName, uniqueId</response>
    [HttpGet("recent")]
    [ProducesResponseType(typeof(IReadOnlyList<AgiConnectionInfo>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<AgiConnectionInfo>> GetRecent([FromQuery] int? lastSeconds = null, [FromQuery] int limit = 50)
    {
        var list = _recentConnections.GetRecent(lastSeconds, limit);
        return Ok(list);
    }

    private static async Task<(bool ok, string message)> TestPortAsync(string host, int port, CancellationToken ct)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(2));
            using var tcp = new TcpClient();
            await tcp.ConnectAsync(host, port, cts.Token).ConfigureAwait(false);
            return (true, "AGI port açık, sunucu dinliyor.");
        }
        catch (OperationCanceledException)
        {
            return (false, "Bağlantı zaman aşımı.");
        }
        catch (Exception ex)
        {
            return (false, $"Port kapalı veya erişilemiyor: {ex.Message}");
        }
    }
}

/// <summary>AGI durum yanıtı. agiUrl: AMI Originate'te kanala gönderilen URL; bore portu ile eşleşmeli.</summary>
public record AgiStatusResponse(bool Ok, int Port, string Message, string? AgiUrl = null);
