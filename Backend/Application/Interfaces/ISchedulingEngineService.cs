using Domain.Entities;

namespace Application.Interfaces;

public interface ISchedulingEngineService
{
    Schedule Generate(
        Department department,
        DateOnly weekStartDate,
        IReadOnlyList<int> requiredEmployeesByDay,
        IReadOnlyDictionary<Guid, IReadOnlySet<DateOnly>> adjacentWeekWorkingDays);
}