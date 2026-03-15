using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;

namespace ViaGuard.Services;

public class VirtualPBXService : IVirtualPBXService
{
    private readonly IVirtualPBXRepository _repository;

    public VirtualPBXService(IVirtualPBXRepository repository) => _repository = repository;

    public async Task<IReadOnlyList<VirtualPBXDto>> GetAllAsync(CancellationToken ct = default)
    {
        var list = await _repository.GetAllAsync(ct).ConfigureAwait(false);
        return list.Select(ToDto).ToList();
    }

    public async Task<VirtualPBXDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await _repository.GetByIdAsync(id, ct).ConfigureAwait(false);
        return entity == null ? null : ToDto(entity);
    }

    public async Task<VirtualPBXDto> CreateAsync(VirtualPBXCreateDto dto, CancellationToken ct = default)
    {
        var entity = new VirtualPBXEntity
        {
            Host = dto.Host,
            Username = dto.Username,
            Password = dto.Password,
            ExternalNumber = dto.ExternalNumber,
            IsActive = dto.IsActive,
            ConnectionType = string.IsNullOrWhiteSpace(dto.ConnectionType) ? "Ari" : dto.ConnectionType.Trim(),
            TrunkName = string.IsNullOrWhiteSpace(dto.TrunkName) ? null : dto.TrunkName.Trim(),
            OutboundContext = string.IsNullOrWhiteSpace(dto.OutboundContext) ? null : dto.OutboundContext.Trim(),
            SipDomain = string.IsNullOrWhiteSpace(dto.SipDomain) ? null : dto.SipDomain.Trim()
        };
        var created = await _repository.AddAsync(entity, ct).ConfigureAwait(false);
        return ToDto(created);
    }

    public async Task UpdateAsync(int id, VirtualPBXUpdateDto dto, CancellationToken ct = default)
    {
        var entity = await _repository.GetByIdAsync(id, ct).ConfigureAwait(false);
        if (entity == null) return;
        if (dto.Host != null) entity.Host = dto.Host;
        if (dto.Username != null) entity.Username = dto.Username;
        if (dto.Password != null) entity.Password = dto.Password;
        if (dto.ExternalNumber != null) entity.ExternalNumber = dto.ExternalNumber;
        if (dto.IsActive.HasValue) entity.IsActive = dto.IsActive.Value;
        if (dto.ConnectionType != null) entity.ConnectionType = string.IsNullOrWhiteSpace(dto.ConnectionType) ? "Ari" : dto.ConnectionType.Trim();
        if (dto.TrunkName != null) entity.TrunkName = string.IsNullOrWhiteSpace(dto.TrunkName) ? null : dto.TrunkName.Trim();
        if (dto.OutboundContext != null) entity.OutboundContext = string.IsNullOrWhiteSpace(dto.OutboundContext) ? null : dto.OutboundContext.Trim();
        if (dto.SipDomain != null) entity.SipDomain = string.IsNullOrWhiteSpace(dto.SipDomain) ? null : dto.SipDomain.Trim();
        await _repository.UpdateAsync(entity, ct).ConfigureAwait(false);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await _repository.DeleteAsync(id, ct).ConfigureAwait(false);
    }

        private static VirtualPBXDto ToDto(VirtualPBXEntity e) => new(
            e.Id,
            e.Host,
            e.Username,
            e.Password,
            e.ExternalNumber,
            e.IsActive,
            e.ConnectionType ?? "Ari",
            e.TrunkName,
            e.OutboundContext,
            e.SipDomain,
            e.CreateTime
        );
}
