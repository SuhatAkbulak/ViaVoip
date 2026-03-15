using System.Net.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ViaGuard.API.Services;
using ViaGuard.Core.Interfaces;
using ViaGuard.Core.Models;

namespace ViaGuard.API.Controllers;

[ApiController]
[Route("api/weaviatedbs")]
[Authorize]
public class WeaviateDbsController : ControllerBase
{
    private readonly IWeaviateConnectionRepository _repo;
    private readonly IHttpClientFactory _httpFactory;

    public WeaviateDbsController(IWeaviateConnectionRepository repo, IHttpClientFactory httpFactory)
    {
        _repo = repo;
        _httpFactory = httpFactory;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WeaviateDbItemDto>>> GetAll(CancellationToken ct)
    {
        var list = await _repo.GetAllAsync(ct).ConfigureAwait(false);
        var dtos = list.Select(e => new WeaviateDbItemDto(e.Id, e.Name, e.Host, e.Port, e.ApiKey, e.Status)).ToList();
        return Ok(dtos);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<WeaviateDbItemDto>> GetById(int id, CancellationToken ct)
    {
        var entity = await _repo.GetByIdAsync(id, ct).ConfigureAwait(false);
        if (entity == null)
            return NotFound();
        return Ok(new WeaviateDbItemDto(entity.Id, entity.Name, entity.Host, entity.Port, entity.ApiKey, entity.Status));
    }

    [HttpPost]
    public async Task<ActionResult<WeaviateDbItemDto>> Create([FromBody] WeaviateDbCreateRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Host))
            return BadRequest(new { message = "Host gerekli." });
        var entity = new WeaviateConnectionEntity
        {
            Name = request.Name?.Trim(),
            Host = request.Host.Trim(),
            Port = request.Port ?? 8080,
            ApiKey = request.ApiKey?.Trim(),
            Status = request.Status ?? 0
        };
        var created = await _repo.AddAsync(entity, ct).ConfigureAwait(false);
        var dto = new WeaviateDbItemDto(created.Id, created.Name, created.Host, created.Port, created.ApiKey, created.Status);
        return CreatedAtAction(nameof(GetAll), (object?)null, dto);
    }

    [HttpPost("{id:int}/objects")]
    public async Task<ActionResult<WeaviateWriteResultDto>> WriteObjects(int id, [FromBody] WeaviateWriteRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.ClassName))
            return BadRequest(new { message = "ClassName is required." });
        if (request.Objects == null || request.Objects.Count == 0)
            return BadRequest(new { message = "At least one object is required." });

        var connection = await _repo.GetByIdAsync(id, ct).ConfigureAwait(false);
        if (connection == null)
            return NotFound();

        try
        {
            var http = _httpFactory.CreateClient();
            var count = await WeaviateWriteService.WriteObjectsAsync(http, connection, request.ClassName.Trim(), request.Objects, ct).ConfigureAwait(false);
            return Ok(new WeaviateWriteResultDto(count));
        }
        catch (InvalidOperationException ex)
        {
            return UnprocessableEntity(new { message = ex.Message });
        }
        catch (HttpRequestException ex)
        {
            return BadRequest(new { message = ex.Message ?? "Weaviate connection or request failed." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message ?? "Write to Weaviate failed." });
        }
    }
}

public record WeaviateDbItemDto(int Id, string? Name, string? Host, int? Port, string? ApiKey, int? Status);
public record WeaviateDbCreateRequest(string? Name, string Host, int? Port, string? ApiKey, int? Status);
public record WeaviateWriteRequest(string ClassName, List<Dictionary<string, object?>> Objects);
public record WeaviateWriteResultDto(int WrittenCount);
