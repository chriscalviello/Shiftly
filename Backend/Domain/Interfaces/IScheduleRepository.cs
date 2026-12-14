using Domain.Entities;

public interface IScheduleRepository
{
    Task<Schedule?> GetByDepartmentAndWeekAsync(
        Guid departmentIdentifier,
        DateOnly weekStartDate,
        CancellationToken ct = default);

    Task<Schedule?> GetByIdentifierAsync(
        Guid identifier,
        CancellationToken ct = default);

    void Add(Schedule schedule);
}