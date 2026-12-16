
using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Interfaces;

namespace Application.Services;

public class ScheduleService : IScheduleService
{
    private readonly IScheduleRepository _scheduleRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ScheduleService(
        IScheduleRepository scheduleRepository,
        IDepartmentRepository departmentRepository,
        IUnitOfWork unitOfWork)
    {
        _scheduleRepository = scheduleRepository;
        _departmentRepository = departmentRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ScheduleDto?> GetByDepartmentAndWeekAsync(
        Guid departmentIdentifier,
        DateOnly weekStartDate,
        CancellationToken ct = default)
    {
        ValidateWeekStartDate(weekStartDate);

        var schedule = await _scheduleRepository
            .GetByDepartmentAndWeekAsync(
                departmentIdentifier,
                weekStartDate,
                ct);

        return schedule == null ? null : MapToDto(schedule);
    }

    public async Task SaveAsync(
        Guid departmentIdentifier,
        DateOnly weekStartDate,
        SaveScheduleRequest request,
        CancellationToken ct = default)
    {
        ValidateWeekStartDate(weekStartDate);

        var department = await _departmentRepository.GetEntityAsync(
            departmentIdentifier,
            includeEmployees: true,
            includeShifts: true,
            cancellationToken: ct);

        if (department == null)
            throw new EntityNotFoundException(
                $"Department with identifier {departmentIdentifier} not found.");

        ValidateShifts(request, department, weekStartDate);

        var employees = department.Employees.ToDictionary(
            e => e.Identifier);

        var departmentShifts = department.Shifts.ToDictionary(
            s => s.Identifier);

        var schedule = await _scheduleRepository
            .GetByDepartmentAndWeekAsync(
                departmentIdentifier,
                weekStartDate,
                ct);

        if (schedule == null)
        {
            schedule = new Schedule(department, weekStartDate);
            _scheduleRepository.Add(schedule);
        }
        else
        {
            schedule.ClearShifts();
        }

        foreach (var shiftRequest in request.Shifts)
        {
            var departmentShift = departmentShifts[
                shiftRequest.DepartmentShiftIdentifier];

            var scheduleShift = schedule.AddShift(
                shiftRequest.Date,
                departmentShift,
                shiftRequest.RequiredEmployees);

            foreach (var employeeIdentifier in shiftRequest.EmployeeIdentifiers)
            {
                var employee = employees[employeeIdentifier];

                scheduleShift.AddAssignment(employee);
            }
        }

        await _unitOfWork.SaveChangesAsync(ct);
    }

    private static void ValidateWeekStartDate(DateOnly weekStartDate)
    {
        if (weekStartDate.DayOfWeek != DayOfWeek.Monday)
            throw new DomainException(
                "The schedule week must start on a Monday.");
    }

    private static void ValidateShifts(
        SaveScheduleRequest request,
        Department department,
        DateOnly weekStartDate)
    {
        if (request.Shifts == null)
            throw new DomainException("Shifts are required.");

        var expectedDates = Enumerable.Range(0, 7)
            .Select(day => weekStartDate.AddDays(day))
            .ToHashSet();

        var departmentShifts = department.Shifts
            .ToDictionary(s => s.Identifier);

        var employeeIdentifiers = department.Employees
            .Select(e => e.Identifier)
            .ToHashSet();

        var usedEmployeeDates = new HashSet<(Guid EmployeeIdentifier, DateOnly Date)>();

        var usedShifts = new HashSet<(Guid DepartmentShiftIdentifier, DateOnly Date)>();

        foreach (var shift in request.Shifts)
        {
            if (!expectedDates.Contains(shift.Date))
                throw new DomainException(
                    "A shift date is outside the selected week.");

            if (shift.RequiredEmployees < 0)
                throw new DomainException(
                    "Required employees cannot be negative.");

            if (!departmentShifts.TryGetValue(
                    shift.DepartmentShiftIdentifier,
                    out var departmentShift))
            {
                throw new DomainException(
                    "A shift does not belong to this department.");
            }

            if (!departmentShift.IsActive)
                throw new DomainException(
                    "Inactive department shifts cannot be scheduled.");

            if (!usedShifts.Add((
                    shift.DepartmentShiftIdentifier,
                    shift.Date)))
            {
                throw new DomainException(
                    "A department shift can only be scheduled once per day.");
            }

            if (shift.EmployeeIdentifiers == null)
                throw new DomainException(
                    "Employee identifiers are required.");

            var assignedEmployees = new HashSet<Guid>();

            foreach (var employeeIdentifier in shift.EmployeeIdentifiers)
            {
                if (!employeeIdentifiers.Contains(employeeIdentifier))
                    throw new DomainException(
                        "An assignment references an employee outside this department.");

                if (!assignedEmployees.Add(employeeIdentifier))
                    throw new DomainException(
                        "An employee cannot be assigned twice to the same shift.");

                if (!usedEmployeeDates.Add((employeeIdentifier, shift.Date)))
                    throw new DomainException(
                        "An employee cannot be assigned to multiple shifts on the same day.");
            }
        }
    }

    private static ScheduleDto MapToDto(Schedule schedule)
    {
        var shifts = schedule.Shifts
            .OrderBy(s => s.Date)
            .ThenBy(s => s.DepartmentShift.StartTime)
            .Select(s => new ScheduleShiftDto(
                s.Identifier,
                s.Date,
                s.DepartmentShift.Identifier,
                s.DepartmentShift.StartTime,
                s.DepartmentShift.EndTime,
                s.RequiredEmployees,
                s.Assignments
                    .OrderBy(a => a.Employee.LastName)
                    .ThenBy(a => a.Employee.FirstName)
                    .Select(a => new ScheduleAssignmentDto(
                        a.Identifier,
                        a.Employee.Identifier,
                        a.Employee.FirstName,
                        a.Employee.LastName,
                        true))
                    .ToList()))
            .ToList();

        return new ScheduleDto(
            schedule.Identifier,
            schedule.Department.Identifier,
            schedule.WeekStartDate,
            shifts);
    }
}
