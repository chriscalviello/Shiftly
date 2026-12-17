namespace Application.DTOs;

public record ScheduleDto(
    Guid Identifier,
    Guid DepartmentIdentifier,
    DateOnly WeekStartDate,
    IReadOnlyList<ScheduleShiftDto> Shifts
);

public record SaveScheduleRequest(
    IReadOnlyList<SaveScheduleShiftRequest> Shifts
);

public record SaveScheduleShiftRequest(
    Guid DepartmentShiftIdentifier,
    DateOnly Date,
    int RequiredEmployees,
    IReadOnlyList<Guid> EmployeeIdentifiers
);

public record GenerateScheduleRequest(
    DateOnly WeekStartDate,
    IReadOnlyList<int> RequiredEmployeesByDay
);