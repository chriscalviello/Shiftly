using Domain.Exceptions;

namespace Domain.Entities
{
    public class ScheduleShift
    {
        public int Id { get; private set; }
        public Guid Identifier { get; private set; }

        public DateOnly Date { get; private set; }

        public int RequiredEmployees { get; private set; }

        public int ScheduleId { get; private set; }
        public Schedule Schedule { get; private set; } = null!;

        public int DepartmentShiftId { get; private set; }
        public DepartmentShift DepartmentShift { get; private set; } = null!;

        private readonly List<ScheduleAssignment> _assignments = new();
        public IReadOnlyCollection<ScheduleAssignment> Assignments => _assignments.AsReadOnly();

        private ScheduleShift() { }

        public ScheduleShift(DateOnly date, int requiredEmployees, Schedule schedule, DepartmentShift departmentShift)
        {
            Schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));
            ScheduleId = schedule.Id;
            DepartmentShift = departmentShift ?? throw new ArgumentNullException(nameof(departmentShift));
            DepartmentShiftId = departmentShift.Id;
            Date = date;
            RequiredEmployees = requiredEmployees;
            Identifier = Guid.NewGuid();
        }

        public void AddAssignment(Employee employee)
        {
            if (employee.DepartmentId != DepartmentShift.DepartmentId)
                throw new DomainException(
                    "The employee does not belong to this department.");

            if (_assignments.Any(a => a.EmployeeId == employee.Id))
                throw new DomainException(
                    "The employee is already assigned to this shift.");

            _assignments.Add(new ScheduleAssignment(this, employee));
        }

        public void ClearAssignments()
        {
            _assignments.Clear();
        }
    }

}

