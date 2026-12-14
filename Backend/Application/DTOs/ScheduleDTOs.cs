namespace Application.DTOs;

public record ScheduleDto(
    Guid Identifier,
    Guid DepartmentIdentifier,
    DateOnly WeekStartDate,
    IReadOnlyList<ScheduleAssignmentDto> Assignments
);

public record SaveScheduleRequest(
    IReadOnlyList<SaveScheduleAssignmentRequest> Assignments
);