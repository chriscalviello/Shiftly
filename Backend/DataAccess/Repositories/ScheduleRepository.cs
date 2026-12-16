using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

public class ScheduleRepository : IScheduleRepository
{
    private readonly AppDbContext _context;

    public ScheduleRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Schedule?> GetByDepartmentAndWeekAsync(
        Guid departmentIdentifier,
        DateOnly weekStartDate,
        CancellationToken ct = default)
    {
        return await _context.Schedules
            .Include(s => s.Department)
            .Include(s => s.Shifts)
                .ThenInclude(s => s.DepartmentShift)
            .Include(s => s.Shifts)
                .ThenInclude(s => s.Assignments)
                    .ThenInclude(a => a.Employee)
            .FirstOrDefaultAsync(
                s => s.Department.Identifier == departmentIdentifier
                     && s.WeekStartDate == weekStartDate,
                ct);
    }

    public async Task<Schedule?> GetByIdentifierAsync(
        Guid identifier,
        CancellationToken ct = default)
    {
        return await _context.Schedules
            .Include(s => s.Department)
            .Include(s => s.Shifts)
                .ThenInclude(s => s.DepartmentShift)
            .Include(s => s.Shifts)
                .ThenInclude(s => s.Assignments)
                    .ThenInclude(a => a.Employee)
            .FirstOrDefaultAsync(
                s => s.Identifier == identifier,
                ct);
    }

    public void Add(Schedule schedule)
    {
        _context.Schedules.Add(schedule);
    }

    public async Task<bool> IsDepartmentShiftUsedAsync(
        Guid departmentShiftIdentifier,
        CancellationToken ct = default)
    {
        return await _context.ScheduleShifts
            .AnyAsync(
                s => s.DepartmentShift.Identifier == departmentShiftIdentifier,
                ct);
    }
}
