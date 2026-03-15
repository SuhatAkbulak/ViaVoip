using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ViaGuard.Core.Models;

namespace ViaGuard.API.Services;

/// <summary>
/// Writes objects to a Weaviate instance (schema + batch).
/// </summary>
public static class WeaviateWriteService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static async Task<int> WriteObjectsAsync(
        HttpClient http,
        WeaviateConnectionEntity connection,
        string className,
        IReadOnlyList<Dictionary<string, object?>> objects,
        CancellationToken ct = default)
    {
        if (objects.Count == 0)
            return 0;

        var baseUrl = BuildBaseUrl(connection);
        var authHeader = string.IsNullOrWhiteSpace(connection.ApiKey) ? null : new AuthenticationHeaderValue("Bearer", connection.ApiKey);
        var weaviateClassName = SanitizeClassName(className);

        await EnsureSchemaAsync(http, baseUrl, authHeader, weaviateClassName, objects[0], ct).ConfigureAwait(false);

        var batchPayload = new { objects = objects.Select(props => new { @class = weaviateClassName, properties = ToWeaviateProperties(props) }).ToList() };
        var batchJson = JsonSerializer.Serialize(batchPayload, JsonOptions);
        using var batchContent = new StringContent(batchJson, Encoding.UTF8, "application/json");
        using var batchRequest = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/v1/batch/objects") { Content = batchContent };
        if (authHeader != null)
            batchRequest.Headers.Authorization = authHeader;

        using var batchResponse = await http.SendAsync(batchRequest, ct).ConfigureAwait(false);
        if (!batchResponse.IsSuccessStatusCode)
        {
            var body = await batchResponse.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            throw new InvalidOperationException($"Weaviate batch write failed ({(int)batchResponse.StatusCode}): {body}");
        }
        return objects.Count;
    }

    private static string BuildBaseUrl(WeaviateConnectionEntity c)
    {
        var host = (c.Host ?? "").Trim();
        var port = c.Port ?? 8080;
        bool isWeaviateCloud = host.EndsWith(".weaviate.cloud", StringComparison.OrdinalIgnoreCase);
        if (isWeaviateCloud)
            return $"https://{host}:443";
        var scheme = port == 443 ? "https" : "http";
        return $"{scheme}://{host}:{port}";
    }

    private static async Task EnsureSchemaAsync(
        HttpClient http,
        string baseUrl,
        AuthenticationHeaderValue? auth,
        string className,
        Dictionary<string, object?> sample,
        CancellationToken ct)
    {
        using var checkRequest = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}/v1/schema/{className}");
        if (auth != null)
            checkRequest.Headers.Authorization = auth;
        using var checkResponse = await http.SendAsync(checkRequest, ct).ConfigureAwait(false);
        if (checkResponse.IsSuccessStatusCode)
            return;

        var properties = sample.Keys
            .Select(k => SanitizePropertyName(k))
            .Where(n => n.Length > 0)
            .Distinct()
            .Select(n => new { name = n, dataType = new[] { "string" } })
            .ToList();
        if (properties.Count == 0)
            return;

        var schemaPayload = new { @class = className, properties };
        var schemaJson = JsonSerializer.Serialize(schemaPayload, JsonOptions);
        using var schemaContent = new StringContent(schemaJson, Encoding.UTF8, "application/json");
        using var schemaRequest = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/v1/schema") { Content = schemaContent };
        if (auth != null)
            schemaRequest.Headers.Authorization = auth;
        using var schemaResponse = await http.SendAsync(schemaRequest, ct).ConfigureAwait(false);
        if (!schemaResponse.IsSuccessStatusCode)
        {
            var body = await schemaResponse.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            throw new InvalidOperationException($"Weaviate schema failed ({(int)schemaResponse.StatusCode}): {body}");
        }
    }

    /// <summary>Weaviate class name: PascalCase, alphanumeric.</summary>
    private static string SanitizeClassName(string? name)
    {
        var s = new string((name ?? "Object").Where(c => char.IsLetterOrDigit(c)).ToArray());
        if (s.Length == 0) return "Object";
        return char.ToUpperInvariant(s[0]) + s[1..].ToLowerInvariant();
    }

    /// <summary>Weaviate property name: camelCase, alphanumeric, must start with letter. "address_city" -> "addressCity".</summary>
    private static string SanitizePropertyName(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return "";
        var parts = key.Split(new[] { '_', '.', ' ', '-' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "";
        var result = parts[0].ToLowerInvariant();
        for (var i = 1; i < parts.Length; i++)
        {
            var p = new string(parts[i].Where(char.IsLetterOrDigit).ToArray());
            if (p.Length == 0) continue;
            result += char.ToUpperInvariant(p[0]) + p[1..].ToLowerInvariant();
        }
        result = new string(result.Where(c => char.IsLetterOrDigit(c)).ToArray());
        if (result.Length > 0 && !char.IsLetter(result[0]))
            result = "p" + result;
        return result;
    }

    private static Dictionary<string, string> ToWeaviateProperties(Dictionary<string, object?> props)
    {
        var result = new Dictionary<string, string>();
        foreach (var (k, v) in props)
        {
            var weaviateKey = SanitizePropertyName(k);
            if (string.IsNullOrEmpty(weaviateKey)) continue;
            if (v == null)
                result[weaviateKey] = "";
            else if (v is JsonElement je)
                result[weaviateKey] = je.ValueKind == JsonValueKind.String ? je.GetString() ?? "" : je.GetRawText();
            else if (v is string s)
                result[weaviateKey] = s;
            else
                result[weaviateKey] = JsonSerializer.Serialize(v);
        }
        return result;
    }
}
