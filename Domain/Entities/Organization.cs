using System.Xml.Linq;
using Domain.Exceptions;

namespace Domain.Entities;

public class Organization
{
    public int Id { get; private set; }
    public Guid Identifier { get; private set; }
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

    public Guid AddDepartment(string departmentName)
    {
        if (_departments.Any(d =>
            string.Equals(d.Name, departmentName,
                StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException("Department already exists.");
        }

        var department = new Department(departmentName, this);

        _departments.Add(department);

        return department.Identifier;
    }

    public void UpdateDepartment(int departmentId, string departmentName)
    {
        var department = GetDepartment(departmentId);

        department.UpdateName(departmentName);
    }

    public void RemoveDepartment(int departmentId)
    {
        var department = GetDepartment(departmentId);

        _departments.Remove(department);
    }

    public Department GetDepartment(int departmentId)
    {
        return _departments.FirstOrDefault(d => d.Id == departmentId)
            ?? throw new DomainException("Department not found.");
    }
}