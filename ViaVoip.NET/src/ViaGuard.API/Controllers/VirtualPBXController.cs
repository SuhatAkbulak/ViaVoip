using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ViaGuard.API.Auth;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;

namespace ViaGuard.API.Controllers;

/// <summary>
/// Santral (Virtual PBX) CRUD. JWT veya X-API-Key ile kimlik doğrulama.
/// </summary>
[ApiController]
[Route("api/virtualpbx")]
[Authorize]
public class VirtualPBXController : ControllerBase
{
    private readonly IVirtualPBXService _service;
    private readonly IHttpClientFactory _httpFactory;

    public VirtualPBXController(IVirtualPBXService service, IHttpClientFactory httpFactory)
    {
        _service = service;
        _httpFactory = httpFactory;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<VirtualPBXDto>>> GetAll(CancellationToken ct)
    {
        var list = await _service.GetAllAsync(ct).ConfigureAwait(false);
        return Ok(list);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VirtualPBXDto>> GetById(int id, CancellationToken ct)
    {
        var item = await _service.GetByIdAsync(id, ct).ConfigureAwait(false);
        if (item == null) return NotFound();
        return Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<VirtualPBXDto>> Create([FromBody] VirtualPBXCreateDto dto, CancellationToken ct)
    {
        var created = await _service.CreateAsync(dto, ct).ConfigureAwait(false);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] VirtualPBXUpdateDto dto, CancellationToken ct)
    {
        await _service.UpdateAsync(id, dto, ct).ConfigureAwait(false);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct).ConfigureAwait(false);
        return NoContent();
    }

    /// <summary>Santral bilgilerini ARI üzerinden test eder (kullanıcı/şifre doğruluğu).</summary>
    [HttpPost("test")]
    public async Task<ActionResult<VirtualPBXTestResult>> TestConnection([FromBody] VirtualPBXTestRequest request, CancellationToken ct)
    {
        var raw = (request.Host ?? "").Trim();
        if (string.IsNullOrEmpty(raw))
            return Ok(new VirtualPBXTestResult(false, "Host boş olamaz."));

        string baseUrl;
        var host = raw.TrimEnd('/');

        // Eğer kullanıcı tam URL girdiyse (http/https), onu baz al.
        if (host.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            host.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            // /ari içeriyorsa ekleme, yoksa ekle
            baseUrl = host.Contains("/ari", StringComparison.OrdinalIgnoreCase)
                ? host
                : $"{host}/ari";
        }
        else
        {
            var port = request.Port ?? 8088;
            var scheme = port == 443 ? "https" : "http";
            baseUrl = $"{scheme}://{host}:{port}/ari";
        }

        var basePath = baseUrl.TrimEnd('/');
        var username = request.Username ?? "";
        var password = request.Password ?? "";

        // Bazı Asterisk kurulumlarında path /ari/asterisk/info, bazılarında /ari/1.0/asterisk/info
        var pathsToTry = new[] { "/asterisk/info", "/1.0/asterisk/info" };

        try
        {
            using var client = _httpFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(8);
            if (!string.IsNullOrEmpty(username) || !string.IsNullOrEmpty(password))
            {
                var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}"));
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);
            }

            string? lastUrl = null;
            System.Net.HttpStatusCode lastStatus = 0;
            string? lastReason = null;

            foreach (var path in pathsToTry)
            {
                var testUrl = $"{basePath}{path}";
                lastUrl = testUrl;
                var res = await client.GetAsync(testUrl, ct).ConfigureAwait(false);
                lastStatus = res.StatusCode;
                lastReason = res.ReasonPhrase;

                if (res.IsSuccessStatusCode)
                    return Ok(new VirtualPBXTestResult(true, "Bağlantı başarılı (ARI). Kullanıcı bilgileri doğru."));
                if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    return Ok(new VirtualPBXTestResult(false, "Kullanıcı adı veya şifre hatalı (401)."));
                if (res.StatusCode != System.Net.HttpStatusCode.NotFound)
                    return Ok(new VirtualPBXTestResult(false, $"ARI yanıtı: {(int)res.StatusCode} {res.ReasonPhrase}. URL: {testUrl}"));
            }

            // ARI 404: MikoPBX kullanılıyorsa 8088'de AJAM (Asterisk Manager over HTTP) açıktır; path /asterisk/rawman
            var serverBase = new Uri(basePath).GetLeftPart(UriPartial.Authority);
            var ajamUrl = $"{serverBase}/asterisk/rawman?action=login&username={Uri.EscapeDataString(username)}&secret={Uri.EscapeDataString(password)}";
            using (var ajamClient = _httpFactory.CreateClient())
            {
                ajamClient.Timeout = TimeSpan.FromSeconds(8);
                var ajamRes = await ajamClient.GetAsync(ajamUrl, ct).ConfigureAwait(false);
                if (ajamRes.IsSuccessStatusCode)
                {
                    var body = await ajamRes.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                    if (body.Contains("Authentication accepted", StringComparison.OrdinalIgnoreCase) ||
                        body.Contains("Response: Success", StringComparison.OrdinalIgnoreCase))
                        return Ok(new VirtualPBXTestResult(true, "Bağlantı başarılı (MikoPBX AJAM). Kullanıcı bilgileri doğru. Not: Çağrı başlatma şu an ARI ile yapılıyor; MikoPBX’te ARI kapalıysa Originate için AMI/AJAM desteği gerekir."));
                    if (body.Contains("Authentication failed", StringComparison.OrdinalIgnoreCase) ||
                        body.Contains("Invalid credentials", StringComparison.OrdinalIgnoreCase))
                        return Ok(new VirtualPBXTestResult(false, "MikoPBX AJAM: Kullanıcı adı veya şifre hatalı."));
                }
            }

            return Ok(new VirtualPBXTestResult(false,
                $"ARI yanıtı: {(int)lastStatus} {lastReason}. Denenen URL: {lastUrl}. MikoPBX kullanıyorsanız AJAM (port 8088) test edildi; ARI bu sunucuda yok."));
        }
        catch (Exception ex)
        {
            return Ok(new VirtualPBXTestResult(false, ex.Message));
        }
    }

    /// <summary>ARI channels originate endpoint'ini doğrudan dener; her path için URL, status ve body döner (debug).</summary>
    [HttpPost("test-ari-originate")]
    public async Task<ActionResult<AriOriginateTestResult>> TestAriOriginate([FromBody] AriOriginateTestRequest request, CancellationToken ct)
    {
        var raw = (request.Host ?? "").Trim();
        if (string.IsNullOrEmpty(raw))
            return Ok(new AriOriginateTestResult("Host boş.", null));

        string baseUrl;
        if (raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(raw);
            baseUrl = uri.GetLeftPart(UriPartial.Authority);
        }
        else
        {
            var port = request.Port ?? 8088;
            var scheme = port == 443 ? "https" : "http";
            baseUrl = $"{scheme}://{raw}:{port}";
        }
        baseUrl += baseUrl.Contains("/ari", StringComparison.OrdinalIgnoreCase) ? "" : "/ari";

        var username = request.Username ?? "";
        var password = request.Password ?? "";
        var body = new
        {
            endpoint = request.Endpoint ?? "PJSIP/test/1234567890",
            extension = request.Extension ?? "1234567890",
            callerId = request.CallerId ?? "0850TEST",
            timeout = 30,
            app = request.App ?? "ViaGuard",
            appArgs = "1"
        };
        var json = JsonSerializer.Serialize(body);

        using var client = _httpFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(15);
        if (!string.IsNullOrEmpty(username) || !string.IsNullOrEmpty(password))
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}")));

        var paths = new[] { "/channels", "/1.0/channels", "/2.0/channels" };
        var attempts = new List<AriOriginateAttempt>();
        foreach (var path in paths)
        {
            var url = baseUrl.TrimEnd('/') + path;
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            var res = await client.PostAsync(url, content, ct).ConfigureAwait(false);
            var resBody = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            attempts.Add(new AriOriginateAttempt(url, (int)res.StatusCode, resBody));
        }

        return Ok(new AriOriginateTestResult(null, attempts));
    }

    /// <summary>Aktif PJSIP endpoint (trunk) listesini döndürür. ARI veya AJAM ile dener.</summary>
    [HttpPost("discover-trunks")]
    public async Task<ActionResult<DiscoverTrunksResult>> DiscoverTrunks([FromBody] VirtualPBXTestRequest request, CancellationToken ct)
    {
        var raw = (request.Host ?? "").Trim();
        if (string.IsNullOrEmpty(raw))
            return Ok(new DiscoverTrunksResult(false, "Host boş olamaz.", null));

        var host = raw.TrimEnd('/');
        var port = request.Port ?? 8088;
        var scheme = port == 443 ? "https" : "http";
        var serverBase = host.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || host.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? new Uri(host).GetLeftPart(UriPartial.Authority)
            : $"{scheme}://{host}:{port}";
        var ariBase = serverBase + (serverBase.Contains("/ari") ? "" : "/ari");
        var username = request.Username ?? "";
        var password = request.Password ?? "";

        try
        {
            using var client = _httpFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);
            if (!string.IsNullOrEmpty(username) || !string.IsNullOrEmpty(password))
            {
                var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}"));
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);
            }

            // ARI endpoints: /ari/1.0/endpoints veya /ari/endpoints (Asterisk versiyonuna göre)
            var ariPaths = new[] { "/1.0/endpoints", "/endpoints" };
            string? json = null;
            foreach (var path in ariPaths)
            {
                var ariUrl = $"{ariBase.TrimEnd('/')}{path}";
                var ariRes = await client.GetAsync(ariUrl, ct).ConfigureAwait(false);
                if (ariRes.IsSuccessStatusCode)
                {
                    json = await ariRes.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                    break;
                }
            }

            if (json != null)
            {
                var names = ParseAriEndpoints(json);
                return Ok(new DiscoverTrunksResult(true, null, names ?? new List<string>()));
            }

            var loginUrl = $"{serverBase}/asterisk/rawman?action=login&username={Uri.EscapeDataString(username)}&secret={Uri.EscapeDataString(password)}";
            using (var ajamClient = _httpFactory.CreateClient())
            {
                ajamClient.Timeout = TimeSpan.FromSeconds(10);
                var loginRes = await ajamClient.GetAsync(loginUrl, ct).ConfigureAwait(false);
                if (!loginRes.IsSuccessStatusCode)
                    return Ok(new DiscoverTrunksResult(false, "AJAM login başarısız.", null));
                if (!loginRes.Headers.TryGetValues("Set-Cookie", out var cookies))
                    return Ok(new DiscoverTrunksResult(false, "Cookie alınamadı.", null));
                var cookie = cookies.FirstOrDefault()?.Split(';')[0].Trim();
                if (string.IsNullOrEmpty(cookie))
                    return Ok(new DiscoverTrunksResult(false, "Cookie alınamadı.", null));

                var epUrl = $"{serverBase}/asterisk/rawman?action=PJSIPShowEndpoints";
                using var req = new HttpRequestMessage(HttpMethod.Get, epUrl);
                req.Headers.Add("Cookie", cookie);
                var epRes = await ajamClient.SendAsync(req, ct).ConfigureAwait(false);
                var body = await epRes.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                var trunks = ParseAjamEndpointList(body);
                return Ok(new DiscoverTrunksResult(true, null, trunks));
            }
        }
        catch (Exception ex)
        {
            return Ok(new DiscoverTrunksResult(false, ex.Message, null));
        }
    }

    /// <summary>ARI endpoints JSON: array of { technology, resource } veya { name, resource }.</summary>
    private static List<string>? ParseAriEndpoints(string json)
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != System.Text.Json.JsonValueKind.Array)
                return null;
            var list = new List<string>();
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                if (el.ValueKind != System.Text.Json.JsonValueKind.Object) continue;
                string? name = null;
                if (el.TryGetProperty("resource", out var r))
                    name = r.GetString();
                if (string.IsNullOrEmpty(name) && el.TryGetProperty("name", out var n))
                    name = n.GetString();
                if (!string.IsNullOrWhiteSpace(name))
                    list.Add(name.Trim());
            }
            return list.Count > 0 ? list : null;
        }
        catch { return null; }
    }

    private static List<string> ParseAjamEndpointList(string body)
    {
        var list = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in body.Split('\n'))
        {
            var s = line.Trim();
            if (s.StartsWith("ObjectName:", StringComparison.OrdinalIgnoreCase))
                list.Add(s["ObjectName:".Length..].Trim());
            else if (s.StartsWith("Endpoint:", StringComparison.OrdinalIgnoreCase))
            {
                var val = s["Endpoint:".Length..].Trim();
                var name = val.Split('/')[0].Trim();
                if (!string.IsNullOrEmpty(name)) list.Add(name);
            }
        }
        return list.OrderBy(x => x).ToList();
    }
}

public record VirtualPBXTestRequest(string? Host, string? Username, string? Password, int? Port);
public record VirtualPBXTestResult(bool Success, string Message);
public record DiscoverTrunksResult(bool Success, string? Message, List<string>? Trunks);

public record AriOriginateTestRequest(string? Host, string? Username, string? Password, int? Port, string? Endpoint, string? Extension, string? CallerId, string? App);
public record AriOriginateTestResult(string? Error, List<AriOriginateAttempt>? Attempts);
public record AriOriginateAttempt(string Url, int StatusCode, string Body);
