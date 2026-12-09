using Games.Application.ExplorationAreaManagement;
using Games.Application.ExplorationAreas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Games.Api;

[ApiController]
[Route("api/games/exploration-areas")]
[Authorize(Roles = "administrator")]
public sealed class ExplorationAreaManagementController : ControllerBase
{
    private readonly ExplorationAreaManagementService _managementService;
    private readonly ExplorationAreaManagementQueries _managementQueries;

    public ExplorationAreaManagementController(
        ExplorationAreaManagementService managementService,
        ExplorationAreaManagementQueries managementQueries)
    {
        _managementService = managementService;
        _managementQueries = managementQueries;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ExplorationAreaSummaryDto>>> GetAll()
    {
        return Ok(await _managementQueries.GetAllAsync());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ExplorationAreaDto>> GetById(Guid id)
    {
        return await _managementQueries.GetByIdAsync(id);
    }

    [HttpGet("{id:guid}/statistics")]
    public async Task<ActionResult<ExplorationAreaStatisticsDto>> GetStatistics(Guid id)
    {
        return await _managementQueries.GetStatisticsAsync(id);
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(SaveExplorationAreaDto dto)
    {
        return await _managementService.CreateAsync(dto);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Update(Guid id, SaveExplorationAreaDto dto)
    {
        await _managementService.UpdateAsync(id, dto);
        return NoContent();
    }

    [HttpPost("{id:guid}/publish")]
    public async Task<ActionResult> Publish(Guid id)
    {
        await _managementService.PublishAsync(id);
        return NoContent();
    }

    [HttpPost("{id:guid}/archive")]
    public async Task<ActionResult> Archive(Guid id)
    {
        await _managementService.ArchiveAsync(id);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _managementService.DeleteAsync(id);
        return NoContent();
    }
}
