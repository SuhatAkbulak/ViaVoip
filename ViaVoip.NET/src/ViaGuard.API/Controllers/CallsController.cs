using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ViaGuard.API.Auth;
using ViaGuard.Core;
using ViaGuard.Core.Interfaces;

namespace ViaGuard.API.Controllers;

/// <summary>Validate / dry-run sonucu.</summary>
public record MaskedCallValidateResult(
    bool Ok,
    string Message,
    int PbxId,
    string FirstNumber,
    string SecondNumber,
    int TimeoutMs,
    string PbxHost);

/// <summary>
/// Outbound çağrılar (masked call, ARI/Ajam).
/// JWT veya X-API-Key ile kimlik doğrulama. API Key ile de çalışır ama pbxId gövdede zorunlu.
/// </summary>
[ApiController]
[Route("api/calls")]
[Authorize]
public class CallsController : ControllerBase
{
    private readonly IAsteriskAriClient _ari;
    private readonly IAsteriskAjamClient _ajam;
    private readonly IVirtualPBXService _pbx;
    private readonly ILogger<CallsController> _logger;
    private readonly ViaGuardOptions _options;

    public CallsController(IAsteriskAriClient ari, IAsteriskAjamClient ajam, IVirtualPBXService pbx, ILogger<CallsController> logger, IOptions<ViaGuardOptions> options)
    {
        _ari = ari;
        _ajam = ajam;
        _pbx = pbx;
        _logger = logger;
        _options = options.Value;
    }

    private async Task<bool> UseAjamAsync(int pbxId, CancellationToken ct)
    {
        var pbx = await _pbx.GetByIdAsync(pbxId, ct).ConfigureAwait(false);
        return string.Equals(pbx?.ConnectionType, "Ajam", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Masked call isteğini doğrular; ARI çağrısı yapmaz. Santral var mı, parametreler geçerli mi kontrol eder.
    /// </summary>
    /// <response code="200">Parametreler geçerli, santral bulundu.</response>
    [HttpPost("masked/validate")]
    [ProducesResponseType(typeof(MaskedCallValidateResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ValidateMaskedCall([FromBody] MaskedCallRequest request, CancellationToken ct)
    {
        if (!request.PbxId.HasValue || request.PbxId.Value < 0)
            return BadRequest("pbxId zorunlu (0, 1, 2, ...). Önce /api/virtualpbx ile santral ekleyip id'sini kullan.");
        if (string.IsNullOrWhiteSpace(request.FirstNumber))
            return BadRequest("firstNumber zorunlu.");
        if (string.IsNullOrWhiteSpace(request.SecondNumber))
            return BadRequest("secondNumber zorunlu.");

        var pbx = await _pbx.GetByIdAsync(request.PbxId.Value, ct).ConfigureAwait(false);
        if (pbx == null)
            return BadRequest($"Santral bulunamadı (pbxId={request.PbxId}). GET /api/virtualpbx ile listeyi kontrol edin.");

        var timeout = request.TimeoutMs is > 0 ? request.TimeoutMs.Value : 30000;
        return Ok(new MaskedCallValidateResult(
            Ok: true,
            Message: "Parametreler geçerli, santral bulundu. Bu adım sadece kontrol — hiç arama yapılmadı. Aramayı başlatmak için «Çağrıyı başlat (ara)» butonuna basın.",
            PbxId: request.PbxId.Value,
            FirstNumber: request.FirstNumber.Trim(),
            SecondNumber: request.SecondNumber.Trim(),
            TimeoutMs: timeout,
            PbxHost: pbx.Host ?? "(boş)"));
    }

    /// <summary>
    /// İki numarayı ARI üzerinden arayıp maskeleme için çağrı başlatır.
    /// </summary>
    /// <remarks>
    /// dryRun=true: ARI'ye istek atmaz, sadece validasyon ve santral kontrolü yapar (200 döner).
    /// </remarks>
    /// <response code="200">İstek başarılı, { "ok": true } döner.</response>
    [HttpPost("masked")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(MaskedCallValidateResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> StartMaskedCall([FromBody] MaskedCallRequest request, [FromQuery] bool dryRun = false, CancellationToken ct = default)
    {
        if (!request.PbxId.HasValue || request.PbxId.Value < 0)
            return BadRequest("pbxId zorunlu (0, 1, 2, ...). Önce /api/virtualpbx ile santral ekleyip id'sini kullan.");
        if (string.IsNullOrWhiteSpace(request.FirstNumber))
            return BadRequest("firstNumber zorunlu.");
        if (string.IsNullOrWhiteSpace(request.SecondNumber))
            return BadRequest("secondNumber zorunlu.");

        var timeout = request.TimeoutMs is > 0 ? request.TimeoutMs.Value : 30000;
        var app = string.IsNullOrWhiteSpace(request.App) ? null : request.App.Trim();

        if (dryRun)
        {
            var pbx = await _pbx.GetByIdAsync(request.PbxId.Value, ct).ConfigureAwait(false);
            if (pbx == null)
                return BadRequest($"Santral bulunamadı (pbxId={request.PbxId}). GET /api/virtualpbx ile listeyi kontrol edin.");
            return Ok(new MaskedCallValidateResult(
                Ok: true,
                Message: "Dry run: parametreler ve santral geçerli. ARI çağrısı yapılmadı.",
                PbxId: request.PbxId.Value,
                FirstNumber: request.FirstNumber.Trim(),
                SecondNumber: request.SecondNumber.Trim(),
                TimeoutMs: timeout,
                PbxHost: pbx.Host ?? "(boş)"));
        }

        try
        {
            var useAjam = await UseAjamAsync(request.PbxId!.Value, ct).ConfigureAwait(false);
            var agiUrl = _options.AgiUrl?.Trim();
            if (useAjam)
            {
                _logger.LogInformation("[MaskedCall] Başlatıldı (Ajam): pbxId={PbxId}, {First}→{Second}, AGI_URL={AgiUrl}", request.PbxId.Value, request.FirstNumber.Trim(), request.SecondNumber.Trim(), agiUrl ?? "(yok)");
                await _ajam.StartMaskedCallAsync(request.PbxId.Value, request.FirstNumber.Trim(), request.SecondNumber.Trim(), timeout, app).ConfigureAwait(false);
            }
            else
            {
                _logger.LogInformation("[MaskedCall] Başlatıldı (ARI): pbxId={PbxId}, {First}→{Second}. Not: ARI ile AGI_URL gönderilmez; AGI için santrali Ajam yapın.", request.PbxId.Value, request.FirstNumber.Trim(), request.SecondNumber.Trim());
                await _ari.StartMaskedCallAsync(request.PbxId.Value, request.FirstNumber.Trim(), request.SecondNumber.Trim(), timeout, app).ConfigureAwait(false);
            }
            return Ok(new { ok = true });
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found") || ex.Message.Contains("boş"))
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            var isNotFound = ex.Message.Contains("NotFound", StringComparison.OrdinalIgnoreCase);
            var isAriError = ex.Message.Contains("InternalServerError", StringComparison.OrdinalIgnoreCase)
                || ex.Message.Contains("Unknown response", StringComparison.OrdinalIgnoreCase);
            string hint;
            string errorTitle;
            if (isNotFound && isAriError)
            {
                errorTitle = "ARI bulunamadı (404). Bu santral MikoPBX ise ARI kapalıdır.";
                hint = "Santraller sayfasından ConnectionType=Ajam (MikoPBX) yapın, Trunk adını kaydedin.";
            }
            else if (isAriError)
            {
                errorTitle = "Asterisk ARI sunucusu hata döndü.";
                hint = "MikoPBX ise ConnectionType=Ajam yapın. ARI kullanıyorsanız Stasis app veya PJSIP endpoint kontrol edin.";
            }
            else if (ex.Message.StartsWith("AMI:", StringComparison.OrdinalIgnoreCase))
            {
                errorTitle = "Çağrı başlatılamadı.";
                hint = "Trunk, SipDomain ve numara formatını kontrol edin. MikoPBX AMI kullanıcı/şifre doğruluğunu doğrulayın.";
            }
            else
            {
                errorTitle = "Çağrı başlatılamadı.";
                hint = ex.Message.Length > 200 ? ex.Message[..200] + "…" : ex.Message;
            }
            var detail = ex.Message.Length > 300 ? ex.Message[..300] + "…" : ex.Message;
            return StatusCode(502, new { error = errorTitle, detail, hint });
        }
    }
}

/// <summary>Masked call isteği. firstNumber / secondNumber maskelemede birinci ve ikinci taraf. X-API-Key kullanıldığında PbxId opsiyonel.</summary>
public record MaskedCallRequest(
    int? PbxId,
    string FirstNumber,
    string SecondNumber,
    int? TimeoutMs,
    string? App);

