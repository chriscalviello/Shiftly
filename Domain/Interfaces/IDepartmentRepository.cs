using Domain.Entities;
using Domain.Projections;

namespace Domain.Interfaces
{
	public interface IDepartmentRepository
	{
        Task<(IReadOnlyList<DepartmentProjection> Items, int Total)> GetPagedAsync(int page, int pageSize, CancellationToken ct = default);

        Task<Department?> GetEntityAsync(Guid identifier, CancellationToken ct = default);
        Task<DepartmentProjection?> GetByIdentifierAsync(Guid identifier, CancellationToken ct = default);

        Task AddAsync(Department department, CancellationToken ct = default);

        void Delete(Department department);
    }
}

