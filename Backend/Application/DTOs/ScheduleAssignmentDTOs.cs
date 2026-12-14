namespace Application.DTOs;

public record ScheduleAssignmentDto(
    Guid Identifier,
    Guid EmployeeIdentifier,
    string FirstName,
    string LastName,
    DateOnly Date,
    bool IsWorking
);

public record SaveScheduleAssignmentRequest(
    Guid EmployeeIdentifier,
    DateOnly Date,
    bool IsWorking
);