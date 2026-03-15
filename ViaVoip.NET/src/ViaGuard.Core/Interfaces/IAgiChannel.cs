namespace ViaGuard.Core.Interfaces;

/// <summary>
/// AGI kanal arayüzü. Asterisk'e komut göndermek için kullanılır.
/// </summary>
public interface IAgiChannel
{
    /// <summary>Kanala ANSWER gönderir.</summary>
    Task AnswerAsync(CancellationToken ct = default);

    /// <summary>Ses dosyası çalar. escapeDigits: dinlenen tuşlar (# = bitir).</summary>
    Task<AgiPlayResult> StreamFileAsync(string filename, string escapeDigits, CancellationToken ct = default);

    /// <summary>Asterisk dialplan komutunu çalıştırır (örn. Dial, Hangup).</summary>
    Task<AgiExecResult> ExecAsync(string application, string options, CancellationToken ct = default);

    /// <summary>Kanal değişkeni okur.</summary>
    Task<string?> GetVariableAsync(string name, CancellationToken ct = default);

    /// <summary>Kanal değişkeni yazar.</summary>
    Task SetVariableAsync(string name, string value, CancellationToken ct = default);

    /// <summary> verbose log yazar.</summary>
    Task VerboseAsync(string message, int level = 1, CancellationToken ct = default);

    /// <summary>Bağlantıyı kapatır.</summary>
    Task HangupAsync(CancellationToken ct = default);
}

public record AgiPlayResult(int ResultCode, int EndPos, string? Digit);
public record AgiExecResult(int ResultCode, string? ResultData);
