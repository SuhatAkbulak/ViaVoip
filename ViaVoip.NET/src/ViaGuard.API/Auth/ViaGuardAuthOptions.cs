using Microsoft.AspNetCore.Authentication;
using Microsoft.IdentityModel.Tokens;

namespace ViaGuard.API.Auth;

/// <summary>
/// Tek authentication scheme: JWT (Bearer) veya X-API-Key.
/// </summary>
public class ViaGuardAuthOptions : AuthenticationSchemeOptions
{
    public const string DefaultSchemeName = "ViaGuard";

    public TokenValidationParameters? TokenValidationParameters { get; set; }
    public string ApiKeyHeaderName { get; set; } = "X-API-Key";
}
