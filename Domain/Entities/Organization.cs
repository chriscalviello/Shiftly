using Domain.Exceptions;

namespace Domain.Entities;

public class Organization
{
    public int Id { get; private set; }
    public Guid Identifier { get; set; }
    public string Name { get; private set; } = null!;

    private readonly List<Department> _departments = new();
    public IReadOnlyCollection<Department> Departments => _departments.AsReadOnly();

    private Organization() { }

    public Organization(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Name is required.");

        Name = name.Trim();
        Identifier = Guid.NewGuid();
    }

    public void UpdateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.", nameof(name));
        Name = name.Trim();
    }

    public void AddDepartment(Department department)
    {
        ArgumentNullException.ThrowIfNull(department);

        if (_departments.Any(d =>
            string.Equals(d.Name, department.Name,
                StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException("Department already exists.");
        }

        _departments.Add(department);
    }

    public bool RemoveDepartment(int departmentId)
    {
        var department = GetDepartment(departmentId);

        return _departments.Remove(department);
    }

    public Department GetDepartment(int departmentId)
    {
        return _departments.FirstOrDefault(d => d.Id == departmentId)
            ?? throw new DomainException("Department not found.");
    }
}