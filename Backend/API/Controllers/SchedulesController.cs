
using API.Authorization;
using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[Authorize]
[ApiController]
[Route("api/departments/{departmentIdentifier:guid}/schedules")]
public class SchedulesController : ControllerBase
{
    private readonly IScheduleService _scheduleService;
    private readonly IOrganizationAccessService _organizationAccessService;

    public SchedulesController(
        IScheduleService scheduleService,
        IOrganizationAccessService organizationAccessService)
    {
        _scheduleService = scheduleService;
        _organizationAccessService = organizationAccessService;
    }

    [HttpGet]
    public async Task<ActionResult<ScheduleDto>> GetByWeek(
        Guid departmentIdentifier,
        [FromQuery] DateOnly weekStartDate,
        CancellationToken ct)
    {
        if (!await _organizationAccessService.CanAccessDepartmentAsync(
                User, departmentIdentifier, ct))
            return NotFound();

        var schedule = await _scheduleService.GetByDepartmentAndWeekAsync(
            departmentIdentifier,
            weekStartDate,
            ct);

        if (schedule == null)
            return NotFound();

        return Ok(schedule);
    }

    [HttpPut]
    public async Task<IActionResult> Save(
        Guid departmentIdentifier,
        [FromQuery] DateOnly weekStartDate,
        [FromBody] SaveScheduleRequest request,
        CancellationToken ct)
    {
        if (!await _organizationAccessService.CanAccessDepartmentAsync(
                User, departmentIdentifier, ct))
            return NotFound();

        await _scheduleService.SaveAsync(
            departmentIdentifier,
            weekStartDate,
            request,
            ct);

        return NoContent();
    }

    [HttpPost("generate")]
    public async Task<ActionResult<ScheduleDto>> Generate(
        Guid departmentIdentifier,
        [FromBody] GenerateScheduleRequest request,
        CancellationToken ct)
    {
        if (!await _organizationAccessService.CanAccessDepartmentAsync(
                User, departmentIdentifier, ct))
            return NotFound();

        var schedule = await _scheduleService.GenerateAsync(
            departmentIdentifier,
            request,
            ct);

        return Ok(schedule);
    }
}
