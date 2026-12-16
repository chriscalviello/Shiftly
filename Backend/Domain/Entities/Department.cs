using Domain.Exceptions;

namespace Domain.Entities
{
    public class Department
    {
        public int Id { get; private set; }
        public Guid Identifier { get; private set; }
        public string Name { get; private set; } = null!;

        public int OrganizationId { get; private set; }
        public Organization Organization { get; private set; } = null!;

        private readonly List<DepartmentShift> _shifts = new();
        public IReadOnlyCollection<DepartmentShift> Shifts => _shifts.AsReadOnly();

        private readonly List<Employee> _employees = new();
        public IReadOnlyCollection<Employee> Employees => _employees.AsReadOnly();

        private Department() { }

        public Department(string name, Organization organization)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new DomainException("Name is required.");

            Name = name.Trim();
            Identifier = Guid.NewGuid();
            Organization = organization ?? throw new ArgumentNullException(nameof(organization));
            OrganizationId = organization.Id;
        }

        public void UpdateName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Name is required.", nameof(name));
            Name = name.Trim();
        }

        public Guid AddShift(TimeOnly startTime, TimeOnly endTime)
        {
            var shift = new DepartmentShift(startTime, endTime, this);

            _shifts.Add(shift);

            return shift.Identifier;
        }

        public void UpdateShift(Guid shiftIdentifier, TimeOnly startTime, TimeOnly endTime)
        {
            var shift = _shifts.FirstOrDefault(
                s => s.Identifier == shiftIdentifier);

            if (shift is null)
                throw new InvalidOperationException("Department shift not found.");

            shift.Update(startTime, endTime);
        }

        public void DeactivateShift(Guid shiftIdentifier)
        {
            var shift = _shifts.FirstOrDefault(
                s => s.Identifier == shiftIdentifier);

            if (shift is null)
                throw new InvalidOperationException("Department shift not found.");

            shift.Deactivate();
        }

        public Guid AddEmployee(string firstName, string lastName)
        {
            var employee = new Employee(this, firstName, lastName);

            if (_employees.Any(e => e.Id == employee.Id))
            {
                throw new DomainException("Employee already exists.");
            }

            _employees.Add(employee);

            return employee.Identifier;
        }

        public bool RemoveEmployee(int employeeId)
        {
            var employee = GetEmployee(employeeId);

            return _employees.Remove(employee);
        }

        public void UpdateEmployee(int employeeId, string firstName, string lastName)
        {
            var employee = GetEmployee(employeeId);

            employee.UpdateName(firstName, lastName);
        }

        public Employee GetEmployee(int employeeId)
        {
            return _employees.FirstOrDefault(d => d.Id == employeeId)
                ?? throw new DomainException("Employee not found.");
        }
    }
}

