using Microsoft.AspNetCore.Authentication;

namespace ViaGuard.API.Auth;

public class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
{
    public const string DefaultHeaderName = "X-API-Key";
    public string HeaderName { get; set; } = DefaultHeaderName;
}
