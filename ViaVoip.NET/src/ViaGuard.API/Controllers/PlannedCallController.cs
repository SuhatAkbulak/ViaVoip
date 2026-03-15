using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;

namespace ViaGuard.API.Controllers;

/// <summary>
/// Planlanmış çağrı kaydı. İlk istek: "bu numara şu numarayı arayacak" kaydı oluşturulur; çağrı gerçekleşince IsUsed işaretlenir.
/// </summary>
[ApiController]
[Route("api/calls/PlannedCall")]
[Authorize]
public class PlannedCallController : ControllerBase
{
    private readonly IPlannedCallRepository _repo;
    private readonly ILogger<PlannedCallController> _logger;

    public PlannedCallController(IPlannedCallRepository repo, ILogger<PlannedCallController> logger)
    {
        _repo = repo;
        _logger = logger;
    }

    /// <summary>
    /// Yeni planlanmış çağrı kaydı oluşturur (callerNumber → targetNumber).
    /// </summary>
    /// <response code="201">Kayıt oluşturuldu.</response>
    [HttpPost]
    [ProducesResponseType(typeof(PlannedCallResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] PlannedCallCreateRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.CallerNumber))
            return BadRequest("callerNumber zorunlu.");
        if (string.IsNullOrWhiteSpace(request.TargetNumber))
            return BadRequest("targetNumber zorunlu.");

        var caller = request.CallerNumber.Trim();
        var target = request.TargetNumber.Trim();
        var expireAt = request.ExpireAt ?? DateTime.UtcNow.AddDays(1);

        var existing = await _repo.GetByCallerNumberAsync(caller, ct).ConfigureAwait(false);
        if (existing != null)
        {
            existing.SipTrunk = request.SipTrunk?.Trim();
            existing.SipID = request.SipId;
            existing.TargetNumber = target;
            existing.ExpireAt = expireAt;
            await _repo.UpdateAsync(existing, ct).ConfigureAwait(false);
            _logger.LogInformation("[PlannedCall] Güncellendi (caller primary): Id={Id}, {Caller}→{Target}", existing.Id, existing.CallerNumber, existing.TargetNumber);
            return CreatedAtAction(nameof(GetById), new { id = existing.Id }, ToResponse(existing));
        }

        var entity = new PlannedCallEntity
        {
            SipTrunk = request.SipTrunk?.Trim(),
            SipID = request.SipId,
            CallerNumber = caller,
            TargetNumber = target,
            ExpireAt = expireAt,
            IsUsed = false
        };
        var created = await _repo.AddAsync(entity, ct).ConfigureAwait(false);
        _logger.LogInformation("[PlannedCall] Oluşturuldu: Id={Id}, {Caller}→{Target}", created.Id, created.CallerNumber, created.TargetNumber);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ToResponse(created));
    }

    /// <summary>
    /// Tüm planlanmış çağrı kayıtlarını listeler.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<PlannedCallResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var list = await _repo.GetAllAsync(ct).ConfigureAwait(false);
        return Ok(list.Select(ToResponse).ToList());
    }

    /// <summary>
    /// Süresi dolmamış ve kullanılmamış planlanmış çağrıları listeler.
    /// </summary>
    [HttpGet("unused")]
    [ProducesResponseType(typeof(IReadOnlyList<PlannedCallResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnused(CancellationToken ct)
    {
        var list = await _repo.GetUnusedAsync(ct).ConfigureAwait(false);
        return Ok(list.Select(ToResponse).ToList());
    }

    /// <summary>
    /// Id ile tek kayıt getirir.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PlannedCallResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var entity = await _repo.GetByIdAsync(id, ct).ConfigureAwait(false);
        if (entity == null) return NotFound();
        return Ok(ToResponse(entity));
    }

    /// <summary>
    /// Kaydı "kullanıldı" olarak işaretler (çağrı gerçekleştiğinde AGI veya başka servis tarafından çağrılabilir).
    /// </summary>
    [HttpPatch("{id:int}/used")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsUsed(int id, CancellationToken ct)
    {
        var entity = await _repo.GetByIdAsync(id, ct).ConfigureAwait(false);
        if (entity == null) return NotFound();
        await _repo.MarkAsUsedAsync(id, ct).ConfigureAwait(false);
        _logger.LogInformation("[PlannedCall] Kullanıldı işaretlendi: Id={Id}", id);
        return NoContent();
    }

    /// <summary>
    /// Süresi geçmiş (ExpireAt &lt; now) tüm kayıtları siler. Silinen adedi döner.
    /// </summary>
    [HttpDelete("expired")]
    [ProducesResponseType(typeof(DeleteCountResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteExpired(CancellationToken ct)
    {
        var count = await _repo.DeleteExpiredAsync(ct).ConfigureAwait(false);
        _logger.LogInformation("[PlannedCall] Deleted {Count} expired record(s)", count);
        return Ok(new DeleteCountResponse(count));
    }

    /// <summary>
    /// Tüm planlanmış çağrı kayıtlarını siler. Silinen adedi döner.
    /// </summary>
    [HttpDelete("all")]
    [ProducesResponseType(typeof(DeleteCountResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteAll(CancellationToken ct)
    {
        var count = await _repo.DeleteAllAsync(ct).ConfigureAwait(false);
        _logger.LogInformation("[PlannedCall] Deleted all: {Count} record(s)", count);
        return Ok(new DeleteCountResponse(count));
    }

    /// <summary>
    /// Planlanmış çağrı kaydını siler. Kayıt yoksa da 204 döner (idempotent).
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _repo.DeleteAsync(id, ct).ConfigureAwait(false);
        _logger.LogInformation("[PlannedCall] Delete requested: Id={Id}", id);
        return NoContent();
    }

    private static PlannedCallResponse ToResponse(PlannedCallEntity e) => new(
        e.Id,
        e.SipTrunk,
        e.SipID,
        e.CallerNumber,
        e.TargetNumber,
        e.CreatedAt,
        e.ExpireAt,
        e.IsUsed
    );
}

/// <summary>Planlanmış çağrı oluşturma isteği.</summary>
public record PlannedCallCreateRequest(string CallerNumber, string TargetNumber, string? SipTrunk = null, int? SipId = null, DateTime? ExpireAt = null);

/// <summary>Toplu silme yanıtı.</summary>
public record DeleteCountResponse(int DeletedCount);

/// <summary>Planlanmış çağrı yanıtı.</summary>
public record PlannedCallResponse(
    int Id,
    string? SipTrunk,
    int? SipId,
    string? CallerNumber,
    string? TargetNumber,
    DateTime? CreatedAt,
    DateTime? ExpireAt,
    bool IsUsed);
