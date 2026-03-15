using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;

namespace ViaGuard.API.Controllers;

[ApiController]
[Route("api/projectsettings")]
[Authorize]
[ApiExplorerSettings(IgnoreApi = true)]
public class ProjectSettingsController : ControllerBase
{
    private readonly IProjectSettingsService _service;
    private readonly IHttpClientFactory _httpFactory;

    public ProjectSettingsController(IProjectSettingsService service, IHttpClientFactory httpFactory)
    {
        _service = service;
        _httpFactory = httpFactory;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectSettingItemDto>>> GetAll(CancellationToken ct)
    {
        var list = await _service.GetAllAsync(ct).ConfigureAwait(false);
        return Ok(list);
    }

    [HttpGet("keys")]
    public async Task<ActionResult<ProjectKeysDto>> GetKeys(CancellationToken ct)
    {
        var keys = await _service.GetKeysAsync(ct).ConfigureAwait(false);
        return Ok(keys);
    }

    [HttpPut("keys")]
    public async Task<IActionResult> SetKeys([FromBody] ProjectKeysDto keys, CancellationToken ct)
    {
        await _service.SetKeysAsync(keys, ct).ConfigureAwait(false);
        return NoContent();
    }

    [HttpPost("keys/generate")]
    public async Task<ActionResult<ProjectKeysDto>> GenerateKeys(CancellationToken ct)
    {
        var keys = await _service.GenerateKeysAsync(ct).ConfigureAwait(false);
        return Ok(keys);
    }

    /// <summary>Regenerate a single key. Body: { "field": "agi" | "project" | "secret" }.</summary>
    [HttpPost("keys/regenerate")]
    public async Task<ActionResult<ProjectKeysDto>> RegenerateKey([FromBody] RegenerateKeyRequest request, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(request?.Field))
            return BadRequest("field is required (agi, project, or secret).");
        var keys = await _service.RegenerateKeyAsync(request.Field, ct).ConfigureAwait(false);
        return Ok(keys);
    }

    /// <summary>Test Weaviate connection. Request body: { host, port?, apiKey? }. Weaviate ayarları artık WeaviateDbs tablosunda; test için body zorunlu.</summary>
    [HttpPost("weaviate/test")]
    public async Task<ActionResult<WeaviateTestResult>> TestWeaviate(CancellationToken ct)
    {
        WeaviateSettingsDto? settings = null;
        if (Request.ContentType?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true)
        {
            try
            {
                settings = await JsonSerializer.DeserializeAsync<WeaviateSettingsDto>(Request.Body, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }, ct).ConfigureAwait(false);
            }
            catch { /* body parse hatası */ }
        }
        var host = (settings?.Host ?? "").Trim();
        if (string.IsNullOrEmpty(host))
            return Ok(new WeaviateTestResult(false, "Host is not configured."));
        if (host.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) host = host["http://".Length..].TrimEnd('/');
        if (host.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) host = host["https://".Length..].TrimEnd('/');

        var isWeaviateCloud = host.Contains("weaviate.cloud", StringComparison.OrdinalIgnoreCase);
        var port = settings?.Port ?? (isWeaviateCloud ? 443 : 8080);
        var scheme = port == 443 ? "https" : "http";
        if (isWeaviateCloud)
        {
            scheme = "https";
            port = 443;
        }
        var baseUrl = $"{scheme}://{host}:{port}";
        var readyUrl = $"{baseUrl.TrimEnd('/')}/v1/.well-known/ready";

        try
        {
            using var client = _httpFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(30);
            if (!string.IsNullOrWhiteSpace(settings?.ApiKey))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings!.ApiKey);
            var res = await client.GetAsync(readyUrl, ct).ConfigureAwait(false);
            return Ok(new WeaviateTestResult(res.IsSuccessStatusCode, res.IsSuccessStatusCode ? "Connected." : $"Status: {res.StatusCode}"));
        }
        catch (Exception ex)
        {
            return Ok(new WeaviateTestResult(false, ex.Message));
        }
    }
}

public record RegenerateKeyRequest(string Field);
public record WeaviateTestResult(bool Success, string Message);
