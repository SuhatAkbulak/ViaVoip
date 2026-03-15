using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ViaGuard.Core.Interfaces;

namespace ViaGuard.API.Auth;

/// <summary>
/// Tek scheme: Önce Authorization: Bearer ile JWT dene, yoksa X-API-Key ile PBX bul.
/// </summary>
public class ViaGuardAuthHandler : AuthenticationHandler<ViaGuardAuthOptions>
{
    public ViaGuardAuthHandler(
        IOptionsMonitor<ViaGuardAuthOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // 1) Bearer token var mı?
        var authHeader = Request.Headers.Authorization.ToString();
        if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var token = authHeader["Bearer ".Length..].Trim();
            if (!string.IsNullOrEmpty(token))
            {
                var result = ValidateJwt(token);
                if (result != null)
                    return result;
                // JWT geçersizse 401 döneriz (Fail), API Key'e düşmeyiz
                return AuthenticateResult.Fail("Geçersiz veya süresi dolmuş token.");
            }
        }

        // 2) X-API-Key var mı? (Proje seviyesi public API key — via_ProjectSettings.Project_ApiKey)
        if (Request.Headers.TryGetValue(Options.ApiKeyHeaderName, out var keyValues) && keyValues.Count > 0)
        {
            var apiKey = keyValues.ToString()?.Trim();
            if (!string.IsNullOrEmpty(apiKey))
            {
                var settingsService = Request.HttpContext.RequestServices.GetService(typeof(IProjectSettingsService)) as IProjectSettingsService;
                if (settingsService == null)
                    return AuthenticateResult.Fail("API Key doğrulama servisi kullanılamıyor.");

                var keys = await settingsService.GetKeysAsync(Request.HttpContext.RequestAborted).ConfigureAwait(false);
                if (!string.Equals(keys.ProjectApiKey, apiKey, StringComparison.Ordinal))
                    return AuthenticateResult.Fail("Geçersiz veya bilinmeyen API Key.");

                var identity = new ClaimsIdentity(Scheme.Name);
                identity.AddClaim(new Claim(ClaimTypes.Name, "via-api-key"));
                var principal = new ClaimsPrincipal(identity);
                return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
            }
        }

        return AuthenticateResult.NoResult();
    }

    private AuthenticateResult? ValidateJwt(string token)
    {
        var validationParameters = Options.TokenValidationParameters;
        if (validationParameters == null)
            return AuthenticateResult.Fail("JWT doğrulama ayarlanmamış.");

        try
        {
            var handler = new JwtSecurityTokenHandler();
            var principal = handler.ValidateToken(token, validationParameters, out _);
            // Aynı scheme adıyla identity'yi işaretle ki [Authorize] tanısın
            var identity = (ClaimsIdentity)principal.Identity!;
            identity = new ClaimsIdentity(identity.Claims, Scheme.Name, identity.NameClaimType, identity.RoleClaimType);
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
            return AuthenticateResult.Success(ticket);
        }
        catch
        {
            return null;
        }
    }
}
