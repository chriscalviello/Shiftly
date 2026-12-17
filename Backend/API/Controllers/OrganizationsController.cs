using Application.DTOs;
using Application.Interfaces;
using Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling MVC for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace API.Controllers
{
    /// <summary>
    /// Endpoints for managing organizations
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class OrganizationsController : Controller
    {
        private readonly IOrganizationService _organizationService;

        public OrganizationsController(IOrganizationService organizationService)
        {
            _organizationService = organizationService;
        }

        /// <summary>
        /// Get an organization by its unique identifier
        /// </summary>
        /// <param name="identifier">The unique identifier of the organization</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>The organization details</returns>
        [HttpGet("{identifier:guid}")]
        [ProducesResponseType(typeof(OrganizationDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<OrganizationDto>> GetOrganization(Guid identifier, CancellationToken ct = default)
        {
            try
            {
                var organization = await _organizationService.GetByIdentifierAsync(identifier, ct);
                return Ok(organization);
            }
            catch (EntityNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        /// <summary>
        /// Get all organizations with pagination
        /// </summary>
        /// <param name="page">Page number (default: 1)</param>
        /// <param name="pageSize">Number of items per page (default: 20)</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Paginated list of organizations</returns>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<OrganizationDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<OrganizationDto>>> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        {
            var organizations = await _organizationService.GetAllOrganizationsAsync(page, pageSize, cancellationToken);

            return Ok(organizations);
        }

        /// <summary>
        /// Update an organization's name
        /// </summary>
        /// <param name="identifier">The unique identifier of the organization</param>
        /// <param name="request">Update details (name)</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>No content on success</returns>
        [HttpPut("{identifier:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Update(
            Guid identifier,
            [FromBody] UpdateOrganizationRequest request,
            CancellationToken ct = default)
        {
            try
            {
                await _organizationService.UpdateOrganizationAsync(identifier, request, ct);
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

        /// <summary>
        /// Create a new organization
        /// </summary>
        /// <param name="request">Organization creation details (name)</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>Location header with the new organization's identifier</returns>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Create(
            [FromBody] CreateOrganizationRequest request,
            CancellationToken ct = default)
        {
            try
            {
                var identifier = await _organizationService.CreateOrganizationAsync(request, ct);

                return Created(
                    Url.Action("GetOrganization", new { identifier }),
                    null
                );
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
        /// Delete an organization and all its departments (cascade delete)
        /// </summary>
        /// <param name="organizationIdentifier">The unique identifier of the organization to delete</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>No content on success</returns>
        [HttpDelete("{organizationIdentifier:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Delete(
            Guid organizationIdentifier,
            CancellationToken ct = default)
        {
            try
            {
                await _organizationService.DeleteOrganizationAsync(organizationIdentifier, ct);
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

        /// <summary>
        /// Get all department's data within the organization
        /// </summary>
        /// <param name="identifier">The unique identifier of the organization</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        [HttpGet("{identifier:guid}/departments")]
        [ProducesResponseType(typeof(IReadOnlyList<DepartmentDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<IReadOnlyList<DepartmentDto>>> GetDepartments(Guid identifier, CancellationToken ct = default)
        {
            try
            {
                var departments = await _organizationService.GetDepartmentsByOrganizationAsync(identifier, ct);

                return Ok(departments);
            }
            catch (EntityNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        /// <summary>
        /// Add a department to an organization
        /// </summary>
        /// <param name="organizationIdentifier">The unique identifier of the organization</param>
        /// <param name="request">Department details (name)</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>Location header with the new charging station's identifier</returns>
        [HttpPost("{organizationIdentifier:guid}/departments")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateDepartment(
            Guid organizationIdentifier,
            [FromBody] CreateDepartmentRequest request,
            CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var identifier = await _organizationService.AddDepartmentAsync(organizationIdentifier, request, ct);

                return Created(
                    Url.Action("GetDepartment", "Departments", new { identifier }),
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
        /// Update an organization's name
        /// </summary>
        /// <param name="organizationIdentifier">The unique identifier of the organization</param>
        /// <param name="departmentIdentifier">The unique identifier of the department</param>
        /// <param name="request">Update details (name)</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>No content on success</returns>
        [HttpPut("{organizationIdentifier:guid}/departments/{departmentIdentifier:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateDepartment(
            Guid organizationIdentifier,
            Guid departmentIdentifier,
            [FromBody] UpdateDepartmentRequest request,
            CancellationToken ct = default)
        {
            try
            {
                await _organizationService.UpdateDepartmentAsync(organizationIdentifier, departmentIdentifier, request, ct);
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

        [HttpDelete("{organizationIdentifier:guid}/departments/{departmentIdentifier:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteChargingStation(
            Guid organizationIdentifier,
            Guid departmentIdentifier,
            CancellationToken ct = default)
        {
            try
            {
                await _organizationService.RemoveDepartmentAsync(organizationIdentifier, departmentIdentifier, ct);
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
    }
}

