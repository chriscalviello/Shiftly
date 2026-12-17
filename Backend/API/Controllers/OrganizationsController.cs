
using API.Authorization;
using Application.DTOs;
using Application.Interfaces;
using Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

/// <summary>
/// Endpoints for managing organizations.
/// </summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class OrganizationsController : Controller
{
    private readonly IOrganizationService _organizationService;
    private readonly IOrganizationAccessService _organizationAccessService;

    public OrganizationsController(
        IOrganizationService organizationService,
        IOrganizationAccessService organizationAccessService)
    {
        _organizationService = organizationService;
        _organizationAccessService = organizationAccessService;
    }

    [HttpGet("{identifier:guid}")]
    [ProducesResponseType(typeof(OrganizationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrganizationDto>> GetOrganization(
        Guid identifier,
        CancellationToken ct = default)
    {
        if (!await _organizationAccessService.CanAccessOrganizationAsync(User, identifier, ct))
            return NotFound();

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

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<OrganizationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<OrganizationDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1)
            return BadRequest("Page and pageSize must be greater than zero.");

        if (await _organizationAccessService.IsAdminAsync(User))
        {
            var organizations = await _organizationService
                .GetAllOrganizationsAsync(page, pageSize, ct);

            return Ok(organizations);
        }

        var identifier = await _organizationAccessService
            .GetAccessibleOrganizationIdentifierAsync(User, ct);

        if (identifier is null)
            return NotFound();

        if (page > 1)
        {
            return Ok(new PagedResult<OrganizationDto>(
                Array.Empty<OrganizationDto>(),
                1,
                page,
                pageSize));
        }

        try
        {
            var organization = await _organizationService
                .GetByIdentifierAsync(identifier.Value, ct);

            return Ok(new PagedResult<OrganizationDto>(
                new[] { organization },
                1,
                1,
                pageSize));
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
    }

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
        if (!await _organizationAccessService.CanAccessOrganizationAsync(User, identifier, ct))
            return NotFound();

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

    [HttpPost]
    [Authorize(Roles = "Admin")]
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
                null);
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

    [HttpDelete("{organizationIdentifier:guid}")]
    [Authorize(Roles = "Admin")]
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

    [HttpGet("{identifier:guid}/departments")]
    [ProducesResponseType(typeof(IReadOnlyList<DepartmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<DepartmentDto>>> GetDepartments(
        Guid identifier,
        CancellationToken ct = default)
    {
        if (!await _organizationAccessService.CanAccessOrganizationAsync(User, identifier, ct))
            return NotFound();

        try
        {
            var departments = await _organizationService
                .GetDepartmentsByOrganizationAsync(identifier, ct);

            return Ok(departments);
        }
        catch (EntityNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }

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
        if (!await _organizationAccessService.CanAccessOrganizationAsync(
                User, organizationIdentifier, ct))
            return NotFound();

        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var identifier = await _organizationService
                .AddDepartmentAsync(organizationIdentifier, request, ct);

            return Created(
                Url.Action("GetDepartment", "Departments", new { identifier }),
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
        if (!await _organizationAccessService.CanAccessOrganizationAsync(
                User, organizationIdentifier, ct))
            return NotFound();

        try
        {
            await _organizationService.UpdateDepartmentAsync(
                organizationIdentifier,
                departmentIdentifier,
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

    [HttpDelete("{organizationIdentifier:guid}/departments/{departmentIdentifier:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteDepartment(
        Guid organizationIdentifier,
        Guid departmentIdentifier,
        CancellationToken ct = default)
    {
        if (!await _organizationAccessService.CanAccessOrganizationAsync(
                User, organizationIdentifier, ct))
            return NotFound();

        try
        {
            await _organizationService.RemoveDepartmentAsync(
                organizationIdentifier,
                departmentIdentifier,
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
}
