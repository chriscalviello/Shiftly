using Domain.Entities;

public interface IScheduleRepository
{
    Task<Schedule?> GetByDepartmentAndWeekAsync(
        Guid departmentIdentifier,
        DateOnly weekStartDate,
        CancellationToken ct = default);

    void Add(Schedule schedule);

    Task<bool> IsDepartmentShiftUsedAsync(
        int departmentShiftId,
        CancellationToken ct = default);
}