using AutoWorkshop.Api.Services;
using AutoWorkshop.Contracts.Customers;
using AutoWorkshop.Contracts.RepairJobs;
using Microsoft.AspNetCore.Mvc;

namespace AutoWorkshop.Api.Controllers;

// Ügyfelek REST végpontjai – üzleti logika itt nincs, minden a service rétegben fut
[ApiController]
[Route("api/customers")]
public sealed class CustomersController(
    ICustomerService customerService,
    IRepairJobService repairJobService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CustomerDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CustomerDto>>> GetAll(CancellationToken cancellationToken)
    {
        IReadOnlyList<CustomerDto> customers = await customerService.GetAllAsync(cancellationToken);
        return Ok(customers);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<CustomerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerDto>> GetById(int id, CancellationToken cancellationToken)
    {
        CustomerDto customer = await customerService.GetByIdAsync(id, cancellationToken);
        return Ok(customer);
    }

    [HttpGet("{id:int}/repair-jobs")]
    [ProducesResponseType<IReadOnlyList<RepairJobDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<RepairJobDto>>> GetRepairJobs(
        int id,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<RepairJobDto> jobs = await repairJobService.GetByCustomerIdAsync(id, cancellationToken);
        return Ok(jobs);
    }

    [HttpPost]
    [ProducesResponseType<CustomerDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CustomerDto>> Create(
        [FromBody] CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        CustomerDto created = await customerService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<CustomerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerDto>> Update(
        int id,
        [FromBody] UpdateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        CustomerDto updated = await customerService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await customerService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
