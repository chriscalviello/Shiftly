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

        public void AddEmployee(Employee employee)
        {
            ArgumentNullException.ThrowIfNull(employee);

            if (_employees.Any(e => e.Id == employee.Id))
            {
                throw new DomainException("Employee already exists.");
            }

            _employees.Add(employee);
        }

        public bool RemoveEmployee(int employeeId)
        {
            var employee = GetEmployee(employeeId);

            return _employees.Remove(employee);
        }

        public Employee GetEmployee(int employeeId)
        {
            return _employees.FirstOrDefault(d => d.Id == employeeId)
                ?? throw new DomainException("Employee not found.");
        }
    }
}

