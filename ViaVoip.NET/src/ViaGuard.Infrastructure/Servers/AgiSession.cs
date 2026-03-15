using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;

namespace ViaGuard.Infrastructure.Servers;

/// <summary>
/// Tek bir AGI TCP bağlantısını yönetir. Protokol okuma/yazma.
/// </summary>
public sealed class AgiSession : IAgiChannel, IAsyncDisposable
{
    private readonly NetworkStream _stream;
    private readonly ILogger _logger;
    private readonly byte[] _buffer = new byte[4096];

    public AgiSession(NetworkStream stream, ILogger logger)
    {
        _stream = stream;
        _logger = logger;
    }

    /// <summary>Asterisk'ten gelen başlangıç değişkenlerini okur (agi_* satırları).</summary>
    public static async Task<AgiRequest> ReadRequestAsync(NetworkStream stream, ILogger logger, CancellationToken ct = default)
    {
        var lines = new List<string>();
        var buffer = new byte[4096];
        var sb = new StringBuilder();

        while (true)
        {
            var n = await stream.ReadAsync(buffer.AsMemory(), ct).ConfigureAwait(false);
            if (n <= 0) break;
            var chunk = Encoding.UTF8.GetString(buffer.AsSpan(0, n));
            sb.Append(chunk);
            if (sb.ToString().Contains("\n\n")) break;
        }

        var text = sb.ToString();
        foreach (var line in text.Split('\n'))
        {
            var s = line.TrimEnd('\r');
            if (string.IsNullOrEmpty(s)) break;
            lines.Add(s);
        }

        return ParseRequest(lines);
    }

    private static AgiRequest ParseRequest(List<string> lines)
    {
        var req = new AgiRequest();
        var args = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var line in lines)
        {
            var idx = line.IndexOf(':');
            if (idx < 0) continue;
            var key = line[..idx].Trim();
            var val = line[(idx + 1)..].Trim();
            args[key] = val;
        }

        req.AgiRequestUrl = Get(args, "agi_request");
        req.AgiChannel = Get(args, "agi_channel") ?? Get(args, "channel");
        req.AgiLanguage = Get(args, "agi_language");
        req.AgiType = Get(args, "agi_type");
        req.AgiUniqueId = Get(args, "agi_uniqueid") ?? Get(args, "uniqueid");
        req.AgiVersion = Get(args, "agi_version");
        req.AgiCallerId = Get(args, "agi_callerid") ?? Get(args, "callerid");
        req.AgiCallerIdName = Get(args, "agi_calleridname") ?? Get(args, "calleridname");
        req.AgiDnid = Get(args, "agi_dnid");
        req.AgiContext = Get(args, "agi_context");
        req.AgiExtension = Get(args, "agi_extension");
        req.AgiPriority = Get(args, "agi_priority");

        var url = req.AgiRequestUrl ?? "";
        var pathMatch = Regex.Match(url, @":\d+/([^?#]+)");
        req.ScriptName = pathMatch.Success ? pathMatch.Groups[1].Value.Trim('/') : "default";
        req.Args = new Dictionary<string, string>(args);

        return req;
    }

    private static string? Get(IReadOnlyDictionary<string, string> d, string key) =>
        d.TryGetValue(key, out var v) ? v : null;

    public async Task AnswerAsync(CancellationToken ct = default) =>
        await SendCommandAsync("ANSWER", "", ct).ConfigureAwait(false);

    public async Task<AgiPlayResult> StreamFileAsync(string filename, string escapeDigits, CancellationToken ct = default)
    {
        var (code, data) = await SendCommandAsync("STREAM FILE", $"{filename} {escapeDigits}", ct).ConfigureAwait(false);
        return ParsePlayResult(code, data);
    }

    public async Task<AgiExecResult> ExecAsync(string application, string options, CancellationToken ct = default)
    {
        var (code, data) = await SendCommandAsync("EXEC", $"{application} \"{options}\"", ct).ConfigureAwait(false);
        return new AgiExecResult(code, data);
    }

    public async Task<string?> GetVariableAsync(string name, CancellationToken ct = default)
    {
        var (_, data) = await SendCommandAsync("GET VARIABLE", name, ct).ConfigureAwait(false);
        return data;
    }

    public async Task SetVariableAsync(string name, string value, CancellationToken ct = default) =>
        await SendCommandAsync("SET VARIABLE", $"{name} \"{value}\"", ct).ConfigureAwait(false);

    public async Task VerboseAsync(string message, int level = 1, CancellationToken ct = default) =>
        await SendCommandAsync("VERBOSE", $"\"{message.Replace("\"", "\\\"")}\" {level}", ct).ConfigureAwait(false);

    public async Task HangupAsync(CancellationToken ct = default) =>
        await SendCommandAsync("HANGUP", "", ct).ConfigureAwait(false);

    private async Task<(int resultCode, string? resultData)> SendCommandAsync(string command, string args, CancellationToken ct)
    {
        try
        {
            var line = string.IsNullOrEmpty(args) ? $"{command}\n" : $"{command} {args}\n";
            var bytes = Encoding.UTF8.GetBytes(line);
            await _stream.WriteAsync(bytes, ct).ConfigureAwait(false);

            var n = await _stream.ReadAsync(_buffer, ct).ConfigureAwait(false);
            if (n <= 0) return (-1, null);
            var response = Encoding.UTF8.GetString(_buffer.AsSpan(0, n)).TrimEnd();
            return ParseResponse(response);
        }
        catch (IOException ex)
        {
            // PBX sık sık bağlantıyı erken kapatır (Broken pipe / Connection reset) — bunlar beklenen durum, stack trace yazma
            var isPeerClosed = ex.Message.Contains("Broken pipe", StringComparison.OrdinalIgnoreCase)
                || ex.Message.Contains("Connection reset by peer", StringComparison.OrdinalIgnoreCase)
                || (ex.InnerException is System.Net.Sockets.SocketException se && se.SocketErrorCode == System.Net.Sockets.SocketError.ConnectionReset);
            if (isPeerClosed)
                _logger.LogDebug("[AGI] PBX bağlantıyı kapattı, komut: {Command}", command);
            else
                _logger.LogWarning(ex, "[AGI] Yazma/okuma hatası, komut: {Command}", command);
            return (-1, null);
        }
    }

    private static (int code, string? data) ParseResponse(string response)
    {
        if (response.StartsWith("200 result=", StringComparison.Ordinal))
        {
            var rest = response["200 result=".Length..];
            var firstSpace = rest.IndexOf(' ');
            var resultStr = firstSpace > 0 ? rest[..firstSpace] : rest.Trim();
            var data = firstSpace > 0 ? rest[(firstSpace + 1)..].Trim() : null;
            int.TryParse(resultStr, out var code);
            return (code, data);
        }
        return (-1, null);
    }

    private static AgiPlayResult ParsePlayResult(int code, string? data)
    {
        var digit = (string?)null;
        var endPos = 0;
        if (!string.IsNullOrEmpty(data))
        {
            foreach (var part in data.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (part.StartsWith("endpos=", StringComparison.Ordinal))
                    _ = int.TryParse(part.AsSpan(7), out endPos);
                else if (part.StartsWith("digit=", StringComparison.Ordinal))
                    digit = part[6..];
            }
        }
        return new AgiPlayResult(code, endPos, digit);
    }

    public async ValueTask DisposeAsync()
    {
        try { _stream.Close(); await _stream.DisposeAsync().ConfigureAwait(false); }
        catch { /* ignore */ }
    }
}
