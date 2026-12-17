using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Microsoft.AspNetCore.Authorization;

namespace API.Controllers;

[Authorize]
[ApiController]
[Route("api/departments/{departmentIdentifier:guid}/schedules")]
public class SchedulesController : ControllerBase
{
    private readonly IScheduleService _scheduleService;

    public SchedulesController(IScheduleService scheduleService)
    {
        _scheduleService = scheduleService;
    }

    [HttpGet]
    public async Task<ActionResult<ScheduleDto>> GetByWeek(
        Guid departmentIdentifier,
        [FromQuery] DateOnly weekStartDate,
        CancellationToken ct)
    {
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
        CancellationToken cancellationToken)
    {
        var schedule = await _scheduleService.GenerateAsync(
            departmentIdentifier,
            request,
            cancellationToken);

        return Ok(schedule);
    }
}