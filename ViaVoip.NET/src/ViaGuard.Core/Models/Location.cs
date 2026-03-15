namespace ViaGuard.Core.Models;

/// <summary>
/// Weaviate / Geo aramasından dönen lokasyon bilgisi.
/// </summary>
public class Location
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double Score { get; set; }
}
