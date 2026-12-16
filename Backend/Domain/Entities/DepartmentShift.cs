
namespace Domain.Entities
{
    public class DepartmentShift
    {
        public int Id { get; private set; }
        public Guid Identifier { get; private set; }

        public TimeOnly StartTime { get; private set; }
        public TimeOnly EndTime { get; private set; }

        public bool IsActive { get; private set; }

        public int DepartmentId { get; private set; }
        public Department Department { get; private set; } = null!;

        private DepartmentShift() { }

        public DepartmentShift(
            TimeOnly startTime,
            TimeOnly endTime,
            Department department)
        {
            SetTimeRange(startTime, endTime);

            Department = department ?? throw new ArgumentNullException(nameof(department));
            DepartmentId = department.Id;

            Identifier = Guid.NewGuid();
            IsActive = true;
        }

        public void Update(TimeOnly startTime, TimeOnly endTime)
        {
            SetTimeRange(startTime, endTime);
        }

        public void Deactivate()
        {
            IsActive = false;
        }

        private void SetTimeRange(TimeOnly startTime, TimeOnly endTime)
        {
            if (endTime <= startTime)
                throw new ArgumentException(
                    "Shift end time must be later than start time.");

            StartTime = startTime;
            EndTime = endTime;
        }
    }
}
