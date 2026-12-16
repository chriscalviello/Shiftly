namespace Application.DTOs
{
    public record DepartmentShiftDto(
        Guid Identifier,
        TimeOnly StartTime,
        TimeOnly EndTime
    );

    public record CreateDepartmentShiftRequest(
        TimeOnly StartTime,
        TimeOnly EndTime
    );

    public record UpdateDepartmentShiftRequest(
        TimeOnly StartTime,
        TimeOnly EndTime
    );

    public record ScheduleShiftDto(
        Guid Identifier,
        DateOnly Date,
        Guid DepartmentShiftIdentifier,
        TimeOnly StartTime,
        TimeOnly EndTime,
        int RequiredEmployees,
        IReadOnlyList<ScheduleAssignmentDto> Assignments
    );
}

