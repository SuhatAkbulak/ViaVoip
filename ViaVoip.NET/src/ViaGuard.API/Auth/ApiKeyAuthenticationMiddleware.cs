using System.Security.Claims;

namespace ViaGuard.API.Auth;

/// <summary>
/// JWT yoksa X-API-Key ile kimlik doğrulama. UseAuthentication sonrası çalışır;
/// User zaten authenticate değilse ve X-API-Key varsa PBX bulunup User set edilir.
/// </summary>
public class ApiKeyAuthenticationMiddleware
{
    private readonly RequestDelegate _next;

    public ApiKeyAuthenticationMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        // Şu an için PBX bazlı API key kullanılmıyor; middleware sadece pipeline'ı devam ettiriyor.
        await _next(context).ConfigureAwait(false);
    }
}
