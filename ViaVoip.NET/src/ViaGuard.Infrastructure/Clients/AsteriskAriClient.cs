using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ViaGuard.Core;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;
using ViaGuard.Infrastructure.Data;

namespace ViaGuard.Infrastructure.Clients;

/// <summary>
/// Asterisk ARI (REST Interface) istemcisi. HttpClient ile POST /channels (originate).
/// Arke.ARI kaldırıldı — RestSharp 110/112 uyumsuzluğu nedeniyle native HTTP kullanılıyor.
/// </summary>
public class AsteriskAriClient : IAsteriskAriClient
{
    private readonly ViaGuardDbContext _db;
    private readonly ViaGuardOptions _options;
    private readonly IHttpClientFactory _httpFactory;
    private readonly ILogger<AsteriskAriClient> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public AsteriskAriClient(
        ViaGuardDbContext db,
        IOptions<ViaGuardOptions> options,
        IHttpClientFactory httpFactory,
        ILogger<AsteriskAriClient> logger)
    {
        _db = db;
        _options = options.Value;
        _httpFactory = httpFactory;
        _logger = logger;
    }

    public async Task OriginateAsync(
        int pbxId,
        string endpoint,
        string extension,
        string callerId,
        int timeoutMs = 30000,
        string? app = null)
    {
        var pbx = await _db.VirtualPBXs.FindAsync(pbxId).ConfigureAwait(false);
        if (pbx == null)
            throw new InvalidOperationException($"VirtualPBX not found (Id={pbxId}).");

        await PostOriginateAsync(pbx, endpoint, extension, callerId, timeoutMs, app ?? _options.Ari.AppName, dialplanContext: null, variables: null).ConfigureAwait(false);
    }

    public async Task StartMaskedCallAsync(
        int pbxId,
        string firstNumber,
        string secondNumber,
        int timeoutMs = 30000,
        string? app = null)
    {
        _logger.LogInformation("[ARI] StartMaskedCall başladı: pbxId={PbxId}, firstNumber={First}, secondNumber={Second}, timeoutMs={Timeout}",
            pbxId, firstNumber, secondNumber, timeoutMs);

        var pbx = await _db.VirtualPBXs.FindAsync(pbxId).ConfigureAwait(false);
        if (pbx == null)
        {
            _logger.LogWarning("[ARI] Santral bulunamadı: pbxId={PbxId}", pbxId);
            throw new InvalidOperationException($"VirtualPBX not found (Id={pbxId}). Veritabanında bu id ile santral yok; önce POST /api/virtualpbx ile ekleyin.");
        }

        var callerId = !string.IsNullOrWhiteSpace(pbx.ExternalNumber)
            ? pbx.ExternalNumber!
            : _options.SystemNumber;

        var appName = string.IsNullOrWhiteSpace(app) ? _options.Ari.AppName : app!;
        var trunk = !string.IsNullOrWhiteSpace(pbx.TrunkName) ? pbx.TrunkName!.Trim() : "NETGSM";
        // Masked call varsayılan: dialplan context (ViaGuardMasked). Stasis app kullanılmaz, "Stasis app doesn't exist" uyarısı olmaz.
        var dialplanContext = _options.AgiDialplanContext?.Trim() ?? "ViaGuardMasked";

        _logger.LogInformation("[ARI] Santral: Host={Host}, CallerId={CallerId}, Trunk={Trunk}, Yön=context={Context}",
            pbx.Host ?? "(boş)", callerId, trunk, dialplanContext);

        try
        {
            // Dialplan (ViaGuardMasked) için channel variable'lar: bridge id + AGI + trunk. Dialplan'da AGI, KVKK sonra ConfBridge veya Dial.
            var bridgeId = Guid.NewGuid().ToString("N");
            var variables = new Dictionary<string, string>
            {
                ["VIAGUARD_BRIDGE_ID"] = bridgeId,
                ["VIAGUARD_TRUNK"] = trunk
            };
            if (!string.IsNullOrWhiteSpace(_options.AgiUrl))
                variables["AGI_URL"] = _options.AgiUrl.Trim();

            var ep1 = $"PJSIP/{firstNumber}@{trunk}";
            _logger.LogInformation("[ARI] Originate 1: endpoint={Ep}, extension={Ext}, callerId={CallerId}, bridgeId={BridgeId}", ep1, firstNumber, callerId, bridgeId);
            await PostOriginateAsync(pbx, ep1, firstNumber, callerId, timeoutMs, appName, dialplanContext, variables).ConfigureAwait(false);
            _logger.LogInformation("[ARI] Originate 1 gönderildi.");

            var ep2 = $"PJSIP/{secondNumber}@{trunk}";
            _logger.LogInformation("[ARI] Originate 2: endpoint={Ep}, extension={Ext}, callerId={CallerId}, bridgeId={BridgeId}", ep2, secondNumber, callerId, bridgeId);
            await PostOriginateAsync(pbx, ep2, secondNumber, callerId, timeoutMs, appName, dialplanContext, variables).ConfigureAwait(false);
            _logger.LogInformation("[ARI] Originate 2 gönderildi.");

            _logger.LogInformation("[ARI] StartMaskedCall tamamlandı. İki kanal dialplan'da ConfBridge(VIAGUARD_BRIDGE_ID) ile aynı odada birleşmeli.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[ARI] Hata: {Message}. Inner: {Inner}", ex.Message, ex.InnerException?.Message);
            throw;
        }
    }

    private async Task PostOriginateAsync(
        VirtualPBXEntity pbx,
        string endpoint,
        string extension,
        string callerId,
        int timeoutMs,
        string appName,
        string? dialplanContext = null,
        IReadOnlyDictionary<string, string>? variables = null)
    {
        var (baseUrl, auth) = BuildAriConfig(pbx);
        var timeoutSec = Math.Max(1, timeoutMs / 1000);
        var paths = new[] { "/channels", "/1.0/channels", "/api/1.0/channels", "/2.0/channels" };

        using var client = _httpFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(60);
        if (auth != null)
            client.DefaultRequestHeaders.Authorization = auth;

        string? lastErr = null;
        var useDialplan = !string.IsNullOrWhiteSpace(dialplanContext);
        var context = useDialplan ? dialplanContext!.Trim() : null;
        const int priority = 1;
        var hasVars = variables != null && variables.Count > 0;

        // 1) Query string (FreePBX / eski ARI) — variables query'de genelde desteklenmez, deniyoruz
        foreach (var path in paths)
        {
            var q = "endpoint=" + Uri.EscapeDataString(endpoint)
                + "&extension=" + Uri.EscapeDataString(extension)
                + "&callerId=" + Uri.EscapeDataString(callerId)
                + "&timeout=" + timeoutSec;
            if (useDialplan)
                q += "&context=" + Uri.EscapeDataString(context!) + "&priority=" + priority;
            else
                q += "&app=" + Uri.EscapeDataString(appName) + "&appArgs=1";
            var url = $"{baseUrl.TrimEnd('/')}{path}?{q}";
            var res = await client.PostAsync(url, null).ConfigureAwait(false);
            if (res.IsSuccessStatusCode)
                return;
            lastErr = await ReadErr(url, res).ConfigureAwait(false);
        }

        // 2) application/x-www-form-urlencoded body (+ variables)
        foreach (var path in paths)
        {
            var url = baseUrl.TrimEnd('/') + path;
            var form = new Dictionary<string, string>
            {
                ["endpoint"] = endpoint,
                ["extension"] = extension,
                ["callerId"] = callerId,
                ["timeout"] = timeoutSec.ToString()
            };
            if (useDialplan)
            {
                form["context"] = context!;
                form["priority"] = priority.ToString();
            }
            else
            {
                form["app"] = appName;
                form["appArgs"] = "1";
            }
            if (hasVars)
            {
                foreach (var kv in variables!)
                    form["variables[" + kv.Key + "]"] = kv.Value;
            }
            using var formContent = new FormUrlEncodedContent(form);
            var res = await client.PostAsync(url, formContent).ConfigureAwait(false);
            if (res.IsSuccessStatusCode)
                return;
            lastErr = await ReadErr(url, res).ConfigureAwait(false);
        }

        // 3) JSON body (+ variables — ARI variables objesi)
        object bodyObj;
        if (useDialplan)
            bodyObj = hasVars
                ? new { endpoint, extension, callerId, timeout = timeoutSec, context, priority, variables }
                : new { endpoint, extension, callerId, timeout = timeoutSec, context, priority };
        else
            bodyObj = hasVars
                ? new { endpoint, extension, callerId, timeout = timeoutSec, app = appName, appArgs = "1", variables }
                : new { endpoint, extension, callerId, timeout = timeoutSec, app = appName, appArgs = "1" };
        var json = JsonSerializer.Serialize(bodyObj, JsonOptions);
        foreach (var path in paths)
        {
            var url = baseUrl.TrimEnd('/') + path;
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            var res = await client.PostAsync(url, content).ConfigureAwait(false);
            if (res.IsSuccessStatusCode)
                return;
            lastErr = await ReadErr(url, res).ConfigureAwait(false);
        }

        var hint = useDialplan
            ? " Dialplan context (ViaGuardMasked) FreePBX'te tanımlı olmalı."
            : " FreePBX: Stasis uygulaması (app) tanımlı olmalı; ARI read_only=no.";
        throw new InvalidOperationException((lastErr ?? "ARI Originate failed.") + hint);
    }

    private static async Task<string> ReadErr(string url, HttpResponseMessage res)
    {
        var errBody = await res.Content.ReadAsStringAsync().ConfigureAwait(false);
        return $"ARI Originate ({url}) → {(int)res.StatusCode}: {errBody}";
    }

    private (string BaseUrl, AuthenticationHeaderValue? Auth) BuildAriConfig(VirtualPBXEntity pbx)
    {
        if (string.IsNullOrWhiteSpace(pbx.Host))
            throw new InvalidOperationException("VirtualPBX.Host boş olamaz.");

        var raw = pbx.Host.Trim();
        string baseUrl;

        if (raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(raw);
            baseUrl = uri.GetLeftPart(UriPartial.Authority);
        }
        else
        {
            var port = _options.Ari.Port;
            var scheme = port == 443 ? "https" : "http";
            baseUrl = $"{scheme}://{raw}:{port}";
        }

        baseUrl += baseUrl.Contains("/ari", StringComparison.OrdinalIgnoreCase) ? "" : "/ari";

        var username = pbx.Username ?? string.Empty;
        var password = pbx.Password ?? string.Empty;
        AuthenticationHeaderValue? auth = null;
        if (!string.IsNullOrEmpty(username) || !string.IsNullOrEmpty(password))
        {
            var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}"));
            auth = new AuthenticationHeaderValue("Basic", credentials);
        }

        return (baseUrl, auth);
    }
}
