using AutoWorkshop.Api.Services;
using AutoWorkshop.Contracts.RepairJobs;
using Microsoft.AspNetCore.Mvc;

namespace AutoWorkshop.Api.Controllers;

// Javítási munkák REST végpontjai (CRUD + PATCH állapotváltás)
[ApiController]
[Route("api/repair-jobs")]
public sealed class RepairJobsController(IRepairJobService repairJobService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RepairJobDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RepairJobDto>>> GetAll(CancellationToken cancellationToken)
    {
        IReadOnlyList<RepairJobDto> jobs = await repairJobService.GetAllAsync(cancellationToken);
        return Ok(jobs);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<RepairJobDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RepairJobDto>> GetById(int id, CancellationToken cancellationToken)
    {
        RepairJobDto job = await repairJobService.GetByIdAsync(id, cancellationToken);
        return Ok(job);
    }

    [HttpPost]
    [ProducesResponseType<RepairJobDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RepairJobDto>> Create(
        [FromBody] CreateRepairJobRequest request,
        CancellationToken cancellationToken)
    {
        RepairJobDto created = await repairJobService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<RepairJobDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RepairJobDto>> Update(
        int id,
        [FromBody] UpdateRepairJobRequest request,
        CancellationToken cancellationToken)
    {
        RepairJobDto updated = await repairJobService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType<RepairJobDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RepairJobDto>> UpdateStatus(
        int id,
        [FromBody] UpdateRepairJobStatusRequest request,
        CancellationToken cancellationToken)
    {
        RepairJobDto updated = await repairJobService.UpdateStatusAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await repairJobService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
