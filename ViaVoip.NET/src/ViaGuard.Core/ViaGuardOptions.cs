namespace ViaGuard.Core;

/// <summary>
/// appsettings.json "ViaGuard" bölümüne map edilecek konfigürasyon.
/// </summary>
public class ViaGuardOptions
{
    public const string SectionName = "ViaGuard";

    public int AgiPort { get; set; } = 4574;
    /// <summary>Varsayılan AGI URL (örn. agi://bore.pub:62045/default). AMI Originate'te Variable: AGI_URL olarak kanala geçer; PBX dialplan'da AGI(${AGI_URL}) kullanılır.</summary>
    public string? AgiUrl { get; set; }
    /// <summary>Doluysa masked call'da Dial yerine Goto kullanılır: kanal önce bu context'e düşer, dialplan'da AGI sonra Dial çalışır; böylece [AGI] tetiklenir. Örn. "ViaGuardMasked". PBX'te bu context ve AGI(${AGI_URL}); Dial(...) tanımlı olmalı.</summary>
    public string? AgiDialplanContext { get; set; }
    /// <summary>1. kişi açtığında çalınacak KVKK anons dosyası (Asterisk ses yolu, örn. "kvkk" veya "custom/kvkk"). Boşsa beep çalınır. MikoPBX'e ses dosyası yüklemen gerekir.</summary>
    public string? AgiKvkkSound { get; set; }
    public string? AmiHost { get; set; }
    public int AmiPort { get; set; } = 5038;
    public int AudioPort { get; set; } = 9090;
    public string SystemNumber { get; set; } = "0850XXXXXXX";

    public WeaviateOptions Weaviate { get; set; } = new();
    public VoskOptions Vosk { get; set; } = new();
    public BiGarajOptions BiGaraj { get; set; } = new();
    public AriOptions Ari { get; set; } = new();
}

/// <summary>Asterisk ARI (REST Interface) bağlantı ayarları. Arke.ARI ile kullanılır.</summary>
public class AriOptions
{
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 8088;
    public string Username { get; set; } = "asterisk";
    public string Password { get; set; } = "asterisk";
    public string AppName { get; set; } = "ViaGuard";
}

public class WeaviateOptions
{
    public string Endpoint { get; set; } = "http://localhost:8080";
}

public class VoskOptions
{
    public string Endpoint { get; set; } = "ws://localhost:2700";
}

public class BiGarajOptions
{
    public string BaseUrl { get; set; } = "https://api.bigaraj.com";
    public string ApiKey { get; set; } = "";
}

/// <summary>
/// Frontend giriş ve JWT ayarları (ana sayfa UI).
/// </summary>
public class FrontendOptions
{
    public const string SectionName = "Frontend";
    public string JwtSecret { get; set; } = "ViaGuard-Frontend-ChangeInProduction-Min32Chars!!";
    public List<FrontendUser> Users { get; set; } = new() { new FrontendUser { Username = "admin", Password = "admin" } };
}

public class FrontendUser
{
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
}
