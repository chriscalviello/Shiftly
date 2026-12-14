using System;
namespace Domain.Entities
{
    public class ScheduleAssignment
    {
        public int Id { get; private set; }
        public Guid Identifier { get; private set; }

        public DateOnly Date { get; private set; }

        public bool IsWorking { get; private set; }

        public int ScheduleId { get; private set; }
        public Schedule Schedule { get; private set; } = null!;

        public int EmployeeId { get; private set; }
        public Employee Employee { get; private set; } = null!;

        private ScheduleAssignment() { }

        public ScheduleAssignment(
            Schedule schedule,
            Employee employee,
            DateOnly date,
            bool isWorking)
        {
            Schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));
            Employee = employee ?? throw new ArgumentNullException(nameof(employee));

            ScheduleId = schedule.Id;
            EmployeeId = employee.Id;
            Date = date;
            IsWorking = isWorking;

            Identifier = Guid.NewGuid();
        }

        public void SetWorkingStatus(bool isWorking)
        {
            IsWorking = isWorking;
        }
    }
}

