namespace Domain.Entities
{
    public class ScheduleAssignment
    {
        public int Id { get; private set; }
        public Guid Identifier { get; private set; }

        public int ScheduleShiftId { get; private set; }
        public ScheduleShift ScheduleShift { get; private set; } = null!;

        public int EmployeeId { get; private set; }
        public Employee Employee { get; private set; } = null!;

        private ScheduleAssignment() { }

        public ScheduleAssignment(
            ScheduleShift scheduleShift,
            Employee employee)
        {
            ScheduleShift = scheduleShift
                ?? throw new ArgumentNullException(nameof(scheduleShift));

            Employee = employee
                ?? throw new ArgumentNullException(nameof(employee));

            ScheduleShiftId = scheduleShift.Id;
            EmployeeId = employee.Id;
            Identifier = Guid.NewGuid();
        }
    }
}