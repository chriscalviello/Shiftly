using System;
using Domain.Exceptions;

namespace Domain.Entities
{
    public class Schedule
    {
        public int Id { get; private set; }
        public Guid Identifier { get; private set; }

        public DateOnly WeekStartDate { get; private set; }

        public int DepartmentId { get; private set; }
        public Department Department { get; private set; } = null!;

        private readonly List<ScheduleShift> _shifts = new();
        public IReadOnlyCollection<ScheduleShift> Shifts => _shifts.AsReadOnly();

        private Schedule() { }

        public Schedule(Department department, DateOnly weekStartDate)
        {
            Department = department ?? throw new ArgumentNullException(nameof(department));
            DepartmentId = department.Id;

            if (weekStartDate.DayOfWeek != DayOfWeek.Monday)
                throw new DomainException("A schedule must start on a Monday.");

            Identifier = Guid.NewGuid();
            WeekStartDate = weekStartDate;
        }

        public ScheduleShift AddShift(
            DateOnly date,
            DepartmentShift departmentShift,
            int requiredEmployees)
        {
            if (date < WeekStartDate || date > WeekStartDate.AddDays(6))
                throw new DomainException("The shift date must belong to this schedule.");

            if (departmentShift.DepartmentId != DepartmentId)
                throw new DomainException("The shift does not belong to this department.");

            var shift = new ScheduleShift(
                date,
                requiredEmployees,
                this,
                departmentShift);

            _shifts.Add(shift);

            return shift;
        }

        public void ClearShifts()
        {
            _shifts.Clear();
        }
    }
}

