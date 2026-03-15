namespace ViaGuard.Core.Models;

/// <summary>
/// API ve servis katmanında tutarlı sonuç dönmek için kullanılır.
/// Swagger/OpenAPI dokümantasyonunda response örnekleri için de kullanılabilir.
/// </summary>
public sealed class ApiResult<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public string? Message { get; init; }

    public static ApiResult<T> Ok(T data, string? message = null) => new()
    {
        Success = true,
        Data = data,
        Message = message
    };

    public static ApiResult<T> Fail(string message, T? data = default) => new()
    {
        Success = false,
        Data = data,
        Message = message
    };
}
