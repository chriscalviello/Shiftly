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

        private readonly List<ScheduleAssignment> _assignments = new();
        public IReadOnlyCollection<ScheduleAssignment> Assignments => _assignments.AsReadOnly();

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

        public void AddAssignment(Employee employee, DateOnly date, bool isWorking)
        {
            if (date < WeekStartDate || date >= WeekStartDate.AddDays(7))
                throw new DomainException("The assignment date is outside the schedule week.");

            if (employee.DepartmentId != DepartmentId)
                throw new DomainException("The employee does not belong to this department.");

            if (_assignments.Any(a =>
                a.EmployeeId == employee.Id && a.Date == date))
                throw new DomainException("An assignment already exists for this employee and date.");

            _assignments.Add(new ScheduleAssignment(this, employee, date, isWorking));
        }

        public void ClearAssignments()
        {
            _assignments.Clear();
        }
    }
}

