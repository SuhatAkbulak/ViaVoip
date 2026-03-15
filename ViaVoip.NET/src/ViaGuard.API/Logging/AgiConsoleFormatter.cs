using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;

namespace ViaGuard.API.Logging;

/// <summary>
/// Konsol formatörü: [AGI] içeren log satırları farklı renkte (cyan) yazılır.
/// </summary>
public sealed class AgiConsoleFormatter : ConsoleFormatter, IDisposable
{
    private const string AgiMarker = "[AGI]";
    private const string AnsiCyan = "\x1b[36m";
    private const string AnsiYellow = "\x1b[33m";
    private const string AnsiReset = "\x1b[0m";

    private readonly IDisposable? _optionsReloadToken;
    private AgiConsoleFormatterOptions _options;

    public AgiConsoleFormatter(IOptionsMonitor<AgiConsoleFormatterOptions> options)
        : base("agi")
    {
        _options = options.CurrentValue;
        _optionsReloadToken = options.OnChange(o => _options = o);
    }

    public override void Write<TState>(in LogEntry<TState> logEntry, IExternalScopeProvider? scopeProvider, TextWriter textWriter)
    {
        var message = logEntry.Formatter != null
            ? logEntry.Formatter(logEntry.State, logEntry.Exception)
            : (logEntry.State?.ToString() ?? "");
        if (message == null) message = "";
        var isAgi = message.Contains(AgiMarker, StringComparison.OrdinalIgnoreCase);

        if (isAgi && _options.UseColors)
        {
            var color = _options.AgiColor switch
            {
                "Yellow" => AnsiYellow,
                "Cyan" => AnsiCyan,
                _ => AnsiCyan
            };
            textWriter.Write(color);
        }

        // Zaman + seviye + kategori + mesaj (basit tek satır)
        var timestamp = DateTime.Now.ToString("HH:mm:ss");
        var level = GetLevelString(logEntry.LogLevel);
        textWriter.Write($"{timestamp} {level} ");
        if (!string.IsNullOrEmpty(logEntry.Category))
            textWriter.Write($"{logEntry.Category} ");
        textWriter.WriteLine(message);
        if (logEntry.Exception != null)
            textWriter.WriteLine(logEntry.Exception.ToString());

        if (isAgi && _options.UseColors)
            textWriter.Write(AnsiReset);
    }

    private static string GetLevelString(LogLevel level) => level switch
    {
        LogLevel.Trace => "trce",
        LogLevel.Debug => "dbug",
        LogLevel.Information => "info",
        LogLevel.Warning => "warn",
        LogLevel.Error => "fail",
        LogLevel.Critical => "crit",
        _ => "    "
    };

    public void Dispose() => _optionsReloadToken?.Dispose();
}

public class AgiConsoleFormatterOptions : ConsoleFormatterOptions
{
    public bool UseColors { get; set; } = true;
    public string AgiColor { get; set; } = "Cyan";
}
