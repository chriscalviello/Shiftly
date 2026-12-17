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
    private readonly ISchedulingEngineService _schedulingEngineService;
    private readonly IUnitOfWork _unitOfWork;

    public ScheduleService(
        IScheduleRepository scheduleRepository,
        IDepartmentRepository departmentRepository,
        ISchedulingEngineService schedulingEngineService,
        IUnitOfWork unitOfWork)
    {
        _scheduleRepository = scheduleRepository;
        _departmentRepository = departmentRepository;
        _schedulingEngineService = schedulingEngineService;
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
            employee => employee.Identifier);

        var departmentShifts = department.Shifts.ToDictionary(
            shift => shift.Identifier);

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

    public async Task<ScheduleDto> GenerateAsync(
        Guid departmentIdentifier,
        GenerateScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.RequiredEmployeesByDay);

        ValidateWeekStartDate(request.WeekStartDate);

        // Generation is only available for weeks after the current week.
        var today = DateOnly.FromDateTime(DateTime.Today);
        var currentWeekStart = GetMonday(today);

        if (request.WeekStartDate <= currentWeekStart)
            throw new InvalidOperationException(
                "Schedules can only be generated for future weeks.");

        if (request.RequiredEmployeesByDay.Count != 7)
            throw new ArgumentException(
                "Exactly seven daily staffing requirements must be provided.");

        if (request.RequiredEmployeesByDay.Any(requirement => requirement < 0))
            throw new ArgumentException(
                "Daily staffing requirements cannot be negative.");

        var department = await _departmentRepository.GetEntityAsync(
            departmentIdentifier,
            includeEmployees: true,
            includeShifts: true,
            cancellationToken: cancellationToken);

        if (department == null)
            throw new EntityNotFoundException(
                $"Department with identifier {departmentIdentifier} not found.");

        if (!department.Employees.Any())
            throw new InvalidOperationException(
                "Cannot generate a schedule without employees.");

        if (!department.Shifts.Any(shift => shift.IsActive))
            throw new InvalidOperationException(
                "Cannot generate a schedule without active shifts.");

        // Do not allow generation to replace an existing schedule.
        // A schedule with no assignments is considered empty.
        var existingSchedule = await _scheduleRepository
            .GetByDepartmentAndWeekAsync(
                departmentIdentifier,
                request.WeekStartDate,
                cancellationToken);

        if (existingSchedule?.Shifts
            .Any(shift => shift.Assignments.Any()) == true)
        {
            throw new InvalidOperationException(
                "This schedule already contains assignments. " +
                "Remove the existing assignments before generating a new schedule.");
        }

        var adjacentWeekWorkingDays =
            await GetAdjacentWeekWorkingDaysAsync(
                departmentIdentifier,
                request.WeekStartDate,
                cancellationToken);

        var schedule = _schedulingEngineService.Generate(
            department,
            request.WeekStartDate,
            request.RequiredEmployeesByDay,
            adjacentWeekWorkingDays);

        // Generation only returns a draft. It does not persist anything.
        return MapToDto(schedule);
    }

    private async Task<IReadOnlyDictionary<Guid, IReadOnlySet<DateOnly>>>
        GetAdjacentWeekWorkingDaysAsync(
            Guid departmentIdentifier,
            DateOnly weekStartDate,
            CancellationToken ct)
    {
        var previousWeek = await _scheduleRepository
            .GetByDepartmentAndWeekAsync(
                departmentIdentifier,
                weekStartDate.AddDays(-7),
                ct);

        var nextWeek = await _scheduleRepository
            .GetByDepartmentAndWeekAsync(
                departmentIdentifier,
                weekStartDate.AddDays(7),
                ct);

        var workingDays = new Dictionary<Guid, HashSet<DateOnly>>();

        foreach (var adjacentSchedule in new[] { previousWeek, nextWeek })
        {
            if (adjacentSchedule == null)
                continue;

            foreach (var shift in adjacentSchedule.Shifts)
            {
                foreach (var assignment in shift.Assignments)
                {
                    var employeeIdentifier = assignment.Employee.Identifier;

                    if (!workingDays.TryGetValue(
                            employeeIdentifier,
                            out var employeeDates))
                    {
                        employeeDates = new HashSet<DateOnly>();
                        workingDays.Add(employeeIdentifier, employeeDates);
                    }

                    employeeDates.Add(shift.Date);
                }
            }
        }

        return workingDays.ToDictionary(
            entry => entry.Key,
            entry => (IReadOnlySet<DateOnly>)entry.Value);
    }

    private static DateOnly GetMonday(DateOnly date)
    {
        var daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;

        return date.AddDays(-daysSinceMonday);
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
            .ToDictionary(shift => shift.Identifier);

        var employeeIdentifiers = department.Employees
            .Select(employee => employee.Identifier)
            .ToHashSet();

        var usedEmployeeDates =
            new HashSet<(Guid EmployeeIdentifier, DateOnly Date)>();

        var usedShifts =
            new HashSet<(Guid DepartmentShiftIdentifier, DateOnly Date)>();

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
            .OrderBy(shift => shift.Date)
            .ThenBy(shift => shift.DepartmentShift.StartTime)
            .Select(shift => new ScheduleShiftDto(
                shift.Identifier,
                shift.Date,
                shift.DepartmentShift.Identifier,
                shift.DepartmentShift.StartTime,
                shift.DepartmentShift.EndTime,
                shift.RequiredEmployees,
                shift.Assignments
                    .OrderBy(assignment => assignment.Employee.LastName)
                    .ThenBy(assignment => assignment.Employee.FirstName)
                    .Select(assignment => new ScheduleAssignmentDto(
                        assignment.Identifier,
                        assignment.Employee.Identifier,
                        assignment.Employee.FirstName,
                        assignment.Employee.LastName,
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