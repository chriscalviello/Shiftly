using Application.DTOs;

namespace Application.Interfaces;

public interface IScheduleService
{
    Task<ScheduleDto?> GetByDepartmentAndWeekAsync(
        Guid departmentIdentifier,
        DateOnly weekStartDate,
        CancellationToken ct = default);

    Task SaveAsync(
        Guid departmentIdentifier,
        DateOnly weekStartDate,
        SaveScheduleRequest request,
        CancellationToken ct = default);

    Task<ScheduleDto> GenerateAsync(
        Guid departmentIdentifier,
        GenerateScheduleRequest request,
        CancellationToken cancellationToken = default);
}