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
        var schedule = await _scheduleRepository
            .GetByDepartmentAndWeekAsync(
                departmentIdentifier,
                weekStartDate,
                ct);

        if (schedule == null)
            return null;

        return MapToDto(schedule);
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
            cancellationToken: ct);

        if (department == null)
            throw new DomainException("Department not found.");

        var employees = department.Employees.ToList();

        ValidateAssignments(request, employees, weekStartDate);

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
            schedule.ClearAssignments();
        }

        foreach (var assignmentRequest in request.Assignments)
        {
            var employee = employees.First(
                e => e.Identifier == assignmentRequest.EmployeeIdentifier);

            schedule.AddAssignment(
                employee,
                assignmentRequest.Date,
                assignmentRequest.IsWorking);
        }

        await _unitOfWork.SaveChangesAsync(ct);
    }

    private static void ValidateWeekStartDate(DateOnly weekStartDate)
    {
        if (weekStartDate.DayOfWeek != DayOfWeek.Monday)
            throw new DomainException(
                "The schedule week must start on a Monday.");
    }

    private static void ValidateAssignments(
        SaveScheduleRequest request,
        IReadOnlyCollection<Employee> employees,
        DateOnly weekStartDate)
    {
        if (employees.Count == 0)
            throw new DomainException(
                "Cannot create a schedule without employees.");

        var expectedDates = Enumerable.Range(0, 7)
            .Select(day => weekStartDate.AddDays(day))
            .ToHashSet();

        var employeeIdentifiers = employees
            .Select(e => e.Identifier)
            .ToHashSet();

        foreach (var assignment in request.Assignments)
        {
            if (!employeeIdentifiers.Contains(
                    assignment.EmployeeIdentifier))
            {
                throw new DomainException(
                    "An assignment references an employee outside this department.");
            }

            if (!expectedDates.Contains(assignment.Date))
            {
                throw new DomainException(
                    "An assignment date is outside the selected week.");
            }
        }

        var duplicates = request.Assignments
            .GroupBy(a => new
            {
                a.EmployeeIdentifier,
                a.Date
            })
            .Any(g => g.Count() > 1);

        if (duplicates)
            throw new DomainException(
                "Duplicate employee assignments were provided.");

        foreach (var employee in employees)
        {
            var employeeAssignments = request.Assignments
                .Where(a => a.EmployeeIdentifier == employee.Identifier)
                .ToList();

            if (employeeAssignments.Count != 7)
                throw new DomainException(
                    "Each employee must have an assignment for all seven days.");

            var workingDays = employeeAssignments.Count(a => a.IsWorking);

            if (workingDays != 5)
                throw new DomainException(
                    "Each employee must have five working days per week.");
        }
    }

    private static ScheduleDto MapToDto(Schedule schedule)
    {
        var assignments = schedule.Assignments
            .OrderBy(a => a.Date)
            .ThenBy(a => a.Employee.LastName)
            .Select(a => new ScheduleAssignmentDto(
                a.Identifier,
                a.Employee.Identifier,
                a.Employee.FirstName,
                a.Employee.LastName,
                a.Date,
                a.IsWorking))
            .ToList();

        return new ScheduleDto(
            schedule.Identifier,
            schedule.Department.Identifier,
            schedule.WeekStartDate,
            assignments);
    }
}