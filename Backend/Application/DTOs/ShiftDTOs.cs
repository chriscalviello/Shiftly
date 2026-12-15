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
}

