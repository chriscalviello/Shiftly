using Application.DTOs;
using Application.Interfaces;
using Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling MVC for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace API.Controllers
{
    /// <summary>
    /// Endpoints for managing employees
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class DepartmentsController : Controller
    {
        private readonly IDepartmentService _departmentService;

        public DepartmentsController(IDepartmentService departmentService)
        {
            _departmentService = departmentService;
        }

        /// <summary>
        /// Get all employee's data within the department
        /// </summary>
        /// <param name="identifier">The unique identifier of the department</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        [HttpGet("{identifier:guid}/employees")]
        [ProducesResponseType(typeof(IReadOnlyList<EmployeeDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> GetEmployees(Guid identifier, CancellationToken ct = default)
        {
            try
            {
                var departments = await _departmentService.GetEmployeesByDepartmentAsync(identifier, ct);

                return Ok(departments);
            }
            catch (EntityNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        /// <summary>
        /// Add an employee to a department
        /// </summary>
        /// <param name="departmentIdentifier">The unique identifier of the department</param>
        /// <param name="request">Employee details (name)</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>Location header with the new employee's identifier</returns>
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
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var identifier = await _departmentService.AddEmployeeAsync(departmentIdentifier, request, ct);

                return Created(
                    Url.Action("GetEmployee", "Employees", new { identifier }),
                    null
                );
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

        /// <summary>
        /// Update an employee's name
        /// </summary>
        /// <param name="departmentIdentifier">The unique identifier of the department</param>
        /// <param name="employeeIdentifier">The unique identifier of the employee</param>
        /// <param name="request">Update details (name)</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>No content on success</returns>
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
            try
            {
                await _departmentService.UpdateEmployeeAsync(departmentIdentifier, employeeIdentifier, request, ct);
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
            try
            {
                await _departmentService.RemoveEmployeeAsync(departmentIdentifier, employeeIdentifier, ct);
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
            CancellationToken ct)
        {
            var shifts = await _departmentService.GetShiftsAsync(
                departmentIdentifier, ct);

            return Ok(shifts);
        }

        [HttpPost("{departmentIdentifier:guid}/shifts")]
        public async Task<ActionResult<DepartmentShiftDto>> AddShift(
            Guid departmentIdentifier,
            CreateDepartmentShiftRequest request,
            CancellationToken ct)
        {
            var shift = await _departmentService.AddShiftAsync(
                departmentIdentifier, request, ct);

            return CreatedAtAction(
                nameof(GetShifts),
                new { departmentIdentifier },
                shift);
        }

        [HttpPut("{departmentIdentifier:guid}/shifts/{shiftIdentifier:guid}")]
        public async Task<IActionResult> UpdateShift(
            Guid departmentIdentifier,
            Guid shiftIdentifier,
            UpdateDepartmentShiftRequest request,
            CancellationToken ct)
        {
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
            CancellationToken ct)
        {
            await _departmentService.RemoveShiftAsync(
                departmentIdentifier,
                shiftIdentifier,
                ct);

            return NoContent();
        }
    }
}

