using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ViaGuard.Core;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;
using ViaGuard.Infrastructure.Data;

namespace ViaGuard.Infrastructure.Clients;

/// <summary>
/// Asterisk AMI TCP istemcisi. Port 5038 üzerinden Login + Originate.
/// MikoPBX için: Channel PJSIP/trunk/sip:num@domain, Application Dial, Data PJSIP/num@trunk
/// </summary>
public class AsteriskAjamClient : IAsteriskAjamClient
{
    private readonly ViaGuardDbContext _db;
    private readonly ViaGuardOptions _options;
    private readonly ILogger<AsteriskAjamClient> _logger;

    public AsteriskAjamClient(
        ViaGuardDbContext db,
        IOptions<ViaGuardOptions> options,
        ILogger<AsteriskAjamClient> logger)
    {
        _db = db;
        _options = options.Value;
        _logger = logger;
    }

    public async Task OriginateAsync(int pbxId, string endpoint, string extension, string callerId, int timeoutMs = 30000, string? app = null)
    {
        var pbx = await _db.VirtualPBXs.FindAsync(pbxId).ConfigureAwait(false);
        if (pbx == null)
            throw new InvalidOperationException($"VirtualPBX not found (Id={pbxId}).");
        var host = GetAmiHost(pbx);
        var agiUrl = _options.AgiUrl?.Trim();
        await SendAmiOriginateAsync(host, pbx.Username ?? "", pbx.Password ?? "", endpoint, "Playback", "silence/1", callerId, timeoutMs, agiUrl).ConfigureAwait(false);
        _logger.LogInformation("[AMI] Originate: {Channel} → Playback silence/1, AGI_URL={AgiUrl}", endpoint, agiUrl ?? "(yok)");
    }

    public async Task StartMaskedCallAsync(int pbxId, string firstNumber, string secondNumber, int timeoutMs = 30000, string? app = null)
    {
        var pbx = await _db.VirtualPBXs.FindAsync(pbxId).ConfigureAwait(false);
        if (pbx == null)
            throw new InvalidOperationException($"VirtualPBX not found (Id={pbxId}).");
        var callerId = !string.IsNullOrWhiteSpace(pbx.ExternalNumber) ? pbx.ExternalNumber! : _options.SystemNumber;
        var trunk = !string.IsNullOrWhiteSpace(pbx.TrunkName) ? pbx.TrunkName!.Trim() : "NETGSM";
        var host = GetAmiHost(pbx);
        var sipDomain = pbx.SipDomain?.Trim();

        var agiUrl = _options.AgiUrl?.Trim();
        var agiContext = _options.AgiDialplanContext?.Trim();
        _logger.LogInformation("[AMI] MaskedCall: AgiDialplanContext={Context} (boşsa Dial=AGI yok, doluysa Goto=AGI var)", agiContext ?? "(boş)");

        if (!string.IsNullOrWhiteSpace(sipDomain))
        {
            var channel = $"PJSIP/{trunk}/sip:{firstNumber}@{sipDomain}";
            if (!string.IsNullOrWhiteSpace(agiContext))
            {
                // Profesyonel yöntem: Application Goto yerine Context/Exten/Priority kullan. Kanal cevap verince
                // doğrudan dialplan'da o context, extension, priority 1'den başlar (Goto uygulaması çalışmaz, kayma olmaz).
                var extraVars = new Dictionary<string, string>
                {
                    ["VIAGUARD_DIAL_TARGET"] = secondNumber,
                    ["VIAGUARD_TRUNK"] = trunk,
                    ["VIAGUARD_SIP_DOMAIN"] = sipDomain
                };
                await SendAmiOriginateToDialplanAsync(host, pbx.Username ?? "", pbx.Password ?? "", channel, agiContext, secondNumber, 1, callerId, timeoutMs, agiUrl, extraVars).ConfigureAwait(false);
                _logger.LogInformation("[AMI] Originate: {Channel} → Context={Context} Exten={Exten} Priority=1 (dialplan), AGI_URL={AgiUrl}", channel, agiContext, secondNumber, agiUrl ?? "(yok)");
            }
            else
            {
                var dialData = $"PJSIP/{secondNumber}@{trunk}";
                await SendAmiOriginateAsync(host, pbx.Username ?? "", pbx.Password ?? "", channel, "Dial", dialData, callerId, timeoutMs, agiUrl).ConfigureAwait(false);
                _logger.LogInformation("[AMI] Originate: {Channel} → Dial {Data}, AGI_URL={AgiUrl} (dialplan yok, AGI tetiklenmez)", channel, dialData, agiUrl ?? "(yok)");
            }
        }
        else
        {
            await SendAmiOriginateAsync(host, pbx.Username ?? "", pbx.Password ?? "", $"PJSIP/{trunk}/{firstNumber}", "Playback", "silence/1", callerId, timeoutMs, agiUrl).ConfigureAwait(false);
            await SendAmiOriginateAsync(host, pbx.Username ?? "", pbx.Password ?? "", $"PJSIP/{trunk}/{secondNumber}", "Playback", "silence/1", callerId, timeoutMs, agiUrl).ConfigureAwait(false);
        }
    }

    private static string ParseAmiMessage(string resp)
    {
        foreach (var line in resp.Split(['\r', '\n']))
        {
            if (line.StartsWith("Message:", StringComparison.OrdinalIgnoreCase))
                return line["Message:".Length..].Trim();
        }
        return "Originate failed";
    }

    private string GetAmiHost(VirtualPBXEntity pbx)
    {
        var raw = !string.IsNullOrWhiteSpace(pbx.Host) ? pbx.Host.Trim() : _options.AmiHost ?? "";
        if (string.IsNullOrWhiteSpace(raw))
            throw new InvalidOperationException("VirtualPBX.Host veya ViaGuard:AmiHost boş.");
        if (raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return new Uri(raw).Host;
        return raw.Split(':')[0];
    }

    private static bool IsLoginSuccess(string resp)
    {
        return resp.Contains("Response: Success", StringComparison.OrdinalIgnoreCase)
            || resp.Contains("Message: Authentication accepted", StringComparison.OrdinalIgnoreCase)
            || resp.Contains("Authentication accepted", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsLoginError(string resp)
    {
        return resp.Contains("Response: Error", StringComparison.OrdinalIgnoreCase)
            || resp.Contains("Authentication failed", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>AMI yanıtı \r\n\r\n ile biter. Birden fazla ReadAsync gerekebilir.</summary>
    private static async Task<string> ReadAmiResponseAsync(Stream stream, Encoding enc, CancellationToken ct = default)
    {
        var sb = new StringBuilder();
        var buf = new byte[512];
        while (sb.Length < 8192)
        {
            var n = await stream.ReadAsync(buf, ct).ConfigureAwait(false);
            if (n == 0) break;
            sb.Append(enc.GetString(buf.AsSpan(0, n)));
            if (sb.ToString().Contains("\r\n\r\n", StringComparison.Ordinal))
                return sb.ToString();
        }
        return sb.ToString();
    }

    private async Task SendAmiOriginateAsync(string host, string username, string password, string channel, string application, string data, string callerId, int timeoutMs, string? agiUrl = null, IReadOnlyDictionary<string, string>? extraVariables = null)
    {
        var port = _options.AmiPort;
        const int maxLoginAttempts = 2;
        for (int attempt = 1; attempt <= maxLoginAttempts; attempt++)
        {
            try
            {
                await SendAmiOriginateCoreAsync(host, port, username, password, channel, application, data, callerId, timeoutMs, agiUrl, extraVariables).ConfigureAwait(false);
                return;
            }
            catch (InvalidOperationException ex) when (ex.Message.StartsWith("AMI Login", StringComparison.OrdinalIgnoreCase) && attempt < maxLoginAttempts)
            {
                _logger.LogInformation("[AMI] Login attempt {Attempt} failed, retrying…", attempt);
                await Task.Delay(300, CancellationToken.None).ConfigureAwait(false);
            }
        }
    }

    /// <summary>AMI Originate with Context/Exten/Priority: kanal cevap verince doğrudan dialplan'da o noktadan başlar (Application Goto değil).</summary>
    private async Task SendAmiOriginateToDialplanAsync(string host, string username, string password, string channel, string context, string exten, int priority, string callerId, int timeoutMs, string? agiUrl = null, IReadOnlyDictionary<string, string>? extraVariables = null)
    {
        var port = _options.AmiPort;
        const int maxLoginAttempts = 2;
        for (int attempt = 1; attempt <= maxLoginAttempts; attempt++)
        {
            try
            {
                await SendAmiOriginateToDialplanCoreAsync(host, port, username, password, channel, context, exten, priority, callerId, timeoutMs, agiUrl, extraVariables).ConfigureAwait(false);
                return;
            }
            catch (InvalidOperationException ex) when (ex.Message.StartsWith("AMI Login", StringComparison.OrdinalIgnoreCase) && attempt < maxLoginAttempts)
            {
                _logger.LogInformation("[AMI] Login attempt {Attempt} failed, retrying…", attempt);
                await Task.Delay(300, CancellationToken.None).ConfigureAwait(false);
            }
        }
    }

    private async Task SendAmiOriginateToDialplanCoreAsync(string host, int port, string username, string password, string channel, string context, string exten, int priority, string callerId, int timeoutMs, string? agiUrl = null, IReadOnlyDictionary<string, string>? extraVariables = null)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var tcp = new TcpClient();
        await tcp.ConnectAsync(host, port, cts.Token).ConfigureAwait(false);
        using var stream = tcp.GetStream();
        var enc = Encoding.UTF8;

        var login = $"Action: Login\r\nUsername: {username}\r\nSecret: {password}\r\n\r\n";
        await stream.WriteAsync(enc.GetBytes(login), cts.Token).ConfigureAwait(false);
        var loginResp = await ReadAmiResponseAsync(stream, enc, cts.Token).ConfigureAwait(false);
        if (IsLoginError(loginResp))
        {
            var msg = ParseAmiMessage(loginResp);
            _logger.LogWarning("[AMI] Login failed: {Msg}", msg);
            throw new InvalidOperationException($"AMI Login: {msg}");
        }
        if (!IsLoginSuccess(loginResp))
            throw new InvalidOperationException($"AMI Login belirsiz yanıt: {loginResp[..Math.Min(200, loginResp.Length)]}");

        var originate = $"Action: Originate\r\nChannel: {channel}\r\nContext: {context}\r\nExten: {exten}\r\nPriority: {priority}\r\nCallerID: {callerId}\r\nTimeout: {timeoutMs}\r\nAsync: true";
        if (!string.IsNullOrWhiteSpace(agiUrl))
            originate += $"\r\nVariable: AGI_URL={agiUrl.Trim()}";
        if (extraVariables != null)
        {
            foreach (var kv in extraVariables)
                if (!string.IsNullOrEmpty(kv.Key) && kv.Value != null)
                    originate += $"\r\nVariable: {kv.Key}={kv.Value}";
        }
        originate += "\r\n\r\n";
        await stream.WriteAsync(enc.GetBytes(originate), cts.Token).ConfigureAwait(false);
        var resp = await ReadAmiResponseAsync(stream, enc, cts.Token).ConfigureAwait(false);
        if (resp.Contains("Response: Error", StringComparison.OrdinalIgnoreCase))
        {
            var msg = ParseAmiMessage(resp);
            _logger.LogWarning("[AMI] Originate failed: {Msg}", msg);
            throw new InvalidOperationException($"AMI: {msg}");
        }
    }

    private async Task SendAmiOriginateCoreAsync(string host, int port, string username, string password, string channel, string application, string data, string callerId, int timeoutMs, string? agiUrl = null, IReadOnlyDictionary<string, string>? extraVariables = null)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var tcp = new TcpClient();
        await tcp.ConnectAsync(host, port, cts.Token).ConfigureAwait(false);
        using var stream = tcp.GetStream();
        var enc = Encoding.UTF8;

        var login = $"Action: Login\r\nUsername: {username}\r\nSecret: {password}\r\n\r\n";
        await stream.WriteAsync(enc.GetBytes(login), cts.Token).ConfigureAwait(false);
        var loginResp = await ReadAmiResponseAsync(stream, enc, cts.Token).ConfigureAwait(false);
        if (IsLoginError(loginResp))
        {
            var msg = ParseAmiMessage(loginResp);
            _logger.LogWarning("[AMI] Login failed: {Msg}", msg);
            throw new InvalidOperationException($"AMI Login: {msg}");
        }
        if (!IsLoginSuccess(loginResp))
            throw new InvalidOperationException($"AMI Login belirsiz yanıt: {loginResp[..Math.Min(200, loginResp.Length)]}");

        var originate = $"Action: Originate\r\nChannel: {channel}\r\nApplication: {application}\r\nData: {data}\r\nCallerID: {callerId}\r\nTimeout: {timeoutMs}\r\nAsync: true";
        if (!string.IsNullOrWhiteSpace(agiUrl))
            originate += $"\r\nVariable: AGI_URL={agiUrl.Trim()}";
        if (extraVariables != null)
        {
            foreach (var kv in extraVariables)
                if (!string.IsNullOrEmpty(kv.Key) && kv.Value != null)
                    originate += $"\r\nVariable: {kv.Key}={kv.Value}";
        }
        originate += "\r\n\r\n";
        await stream.WriteAsync(enc.GetBytes(originate), cts.Token).ConfigureAwait(false);
        var resp = await ReadAmiResponseAsync(stream, enc, cts.Token).ConfigureAwait(false);
        if (resp.Contains("Response: Error", StringComparison.OrdinalIgnoreCase))
        {
            var msg = ParseAmiMessage(resp);
            _logger.LogWarning("[AMI] Originate failed: {Msg}", msg);
            throw new InvalidOperationException($"AMI: {msg}");
        }
    }
}
