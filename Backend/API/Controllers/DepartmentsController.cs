
using API.Authorization;
using Application.DTOs;
using Application.Interfaces;
using Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

/// <summary>
/// Endpoints for managing employees and department shifts.
/// </summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class DepartmentsController : Controller
{
    private readonly IDepartmentService _departmentService;
    private readonly IOrganizationAccessService _organizationAccessService;

    public DepartmentsController(
        IDepartmentService departmentService,
        IOrganizationAccessService organizationAccessService)
    {
        _departmentService = departmentService;
        _organizationAccessService = organizationAccessService;
    }

    [HttpGet("{identifier:guid}/employees")]
    [ProducesResponseType(typeof(IReadOnlyList<EmployeeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> GetEmployees(
        Guid identifier,
        CancellationToken ct = default)
    {
        if (!await _organizationAccessService.CanAccessDepartmentAsync(User, identifier, ct))
            return NotFound();

        try
        {
            var employees = await _departmentService
                .GetEmployeesByDepartmentAsync(identifier, ct);

            return Ok(employees);
        }
        catch (EntityNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }

    [HttpPost("{departmentIdentifier:guid}/employees")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateEmployee(
        Guid departmentIdentifier,
        [FromBody] CreateEmployeeRequest request,
        CancellationToken ct = default)
    {
        if (!await _organizationAccessService.CanAccessDepartmentAsync(
                User, departmentIdentifier, ct))
            return NotFound();

        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var identifier = await _departmentService
                .AddEmployeeAsync(departmentIdentifier, request, ct);

            return Created(
                Url.Action("GetEmployee", "Employees", new { identifier }),
                null);
        }
        catch (EntityNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (DomainException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, "An unexpected error occurred");
        }
    }

    [HttpPut("{departmentIdentifier:guid}/employees/{employeeIdentifier:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateDepartment(
        Guid departmentIdentifier,
        Guid employeeIdentifier,
        [FromBody] UpdateEmployeeRequest request,
        CancellationToken ct = default)
    {
        if (!await _organizationAccessService.CanAccessDepartmentAsync(
                User, departmentIdentifier, ct))
            return NotFound();

        try
        {
            await _departmentService.UpdateEmployeeAsync(
                departmentIdentifier,
                employeeIdentifier,
                request,
                ct);

            return NoContent();
        }
        catch (EntityNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (DomainException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, "An unexpected error occurred");
        }
    }

    [HttpDelete("{departmentIdentifier:guid}/employees/{employeeIdentifier:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteEmployee(
        Guid departmentIdentifier,
        Guid employeeIdentifier,
        CancellationToken ct = default)
    {
        if (!await _organizationAccessService.CanAccessDepartmentAsync(
                User, departmentIdentifier, ct))
            return NotFound();

        try
        {
            await _departmentService.RemoveEmployeeAsync(
                departmentIdentifier,
                employeeIdentifier,
                ct);

            return NoContent();
        }
        catch (EntityNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (DomainException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception)
        {
            return StatusCode(500, "An unexpected error occurred");
        }
    }

    [HttpGet("{departmentIdentifier:guid}/shifts")]
    public async Task<ActionResult<IReadOnlyList<DepartmentShiftDto>>> GetShifts(
        Guid departmentIdentifier,
        CancellationToken ct = default)
    {
        if (!await _organizationAccessService.CanAccessDepartmentAsync(
                User, departmentIdentifier, ct))
            return NotFound();

        var shifts = await _departmentService.GetShiftsAsync(
            departmentIdentifier,
            ct);

        return Ok(shifts);
    }

    [HttpPost("{departmentIdentifier:guid}/shifts")]
    public async Task<ActionResult<DepartmentShiftDto>> AddShift(
        Guid departmentIdentifier,
        [FromBody] CreateDepartmentShiftRequest request,
        CancellationToken ct = default)
    {
        if (!await _organizationAccessService.CanAccessDepartmentAsync(
                User, departmentIdentifier, ct))
            return NotFound();

        var shift = await _departmentService.AddShiftAsync(
            departmentIdentifier,
            request,
            ct);

        return CreatedAtAction(
            nameof(GetShifts),
            new { departmentIdentifier },
            shift);
    }

    [HttpPut("{departmentIdentifier:guid}/shifts/{shiftIdentifier:guid}")]
    public async Task<IActionResult> UpdateShift(
        Guid departmentIdentifier,
        Guid shiftIdentifier,
        [FromBody] UpdateDepartmentShiftRequest request,
        CancellationToken ct = default)
    {
        if (!await _organizationAccessService.CanAccessDepartmentAsync(
                User, departmentIdentifier, ct))
            return NotFound();

        await _departmentService.UpdateShiftAsync(
            departmentIdentifier,
            shiftIdentifier,
            request,
            ct);

        return NoContent();
    }

    [HttpDelete("{departmentIdentifier:guid}/shifts/{shiftIdentifier:guid}")]
    public async Task<IActionResult> RemoveShift(
        Guid departmentIdentifier,
        Guid shiftIdentifier,
        CancellationToken ct = default)
    {
        if (!await _organizationAccessService.CanAccessDepartmentAsync(
                User, departmentIdentifier, ct))
            return NotFound();

        await _departmentService.RemoveShiftAsync(
            departmentIdentifier,
            shiftIdentifier,
            ct);

        return NoContent();
    }
}
