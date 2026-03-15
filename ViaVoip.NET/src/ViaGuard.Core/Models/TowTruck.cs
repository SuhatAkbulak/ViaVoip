namespace ViaGuard.Core.Models;

/// <summary>
/// BiGaraj'dan dönen çekici / yardım sağlayıcı bilgisi.
/// </summary>
public class TowTruck
{
    public string Id { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public double? DistanceKm { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}
