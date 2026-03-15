namespace ViaGuard.API.Auth;

/// <summary>
/// Claim ve scheme isimleri — controller'larda kullanım için.
/// </summary>
public static class ViaGuardAuthConstants
{
    public const string SchemeName = ViaGuardAuthOptions.DefaultSchemeName;
    /// <summary>API Key ile girişte principal'a eklenen PBX id claim.</summary>
    public const string PbxIdClaimType = "pbx_id";
}
