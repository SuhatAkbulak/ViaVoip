namespace ViaGuard.Core.Models;

public record VirtualPBXDto(
    int Id,
    string? Host,
    string? Username,
    string? Password,
    string? ExternalNumber,
    int IsActive,
    string? ConnectionType,
    string? TrunkName,
    string? OutboundContext,
    string? SipDomain,
    DateTime? CreateTime
);

public record VirtualPBXCreateDto(
    string? Host,
    string? Username,
    string? Password,
    string? ExternalNumber,
    int IsActive = 0,
    string? ConnectionType = "Ari",
    string? TrunkName = null,
    string? OutboundContext = null,
    string? SipDomain = null);

public record VirtualPBXUpdateDto(
    string? Host,
    string? Username,
    string? Password,
    string? ExternalNumber,
    int? IsActive,
    string? ConnectionType = null,
    string? TrunkName = null,
    string? OutboundContext = null,
    string? SipDomain = null);
