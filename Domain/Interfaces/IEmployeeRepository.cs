using Domain.Entities;
using Domain.Projections;

namespace Domain.Interfaces;

public interface IEmployeeRepository
{
    Task<(IReadOnlyList<EmployeeProjection> Items, int Total)> GetPagedAsync(int page, int pageSize, CancellationToken ct = default);

    Task<Employee?> GetEntityAsync(Guid identifier, CancellationToken cancellationToken = default);
    Task<EmployeeProjection?> GetByIdentifierAsync(Guid identifier, CancellationToken ct = default);

    Task AddAsync(Employee employee, CancellationToken ct = default);

    void Delete(Employee employee);
}
