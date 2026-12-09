using Domain.Entities;
using Domain.Projections;

namespace Domain.Interfaces;

public interface IOrganizationRepository
{
    Task<(IReadOnlyList<OrganizationProjection> Items, int Total)> GetPagedAsync(int page, int pageSize, CancellationToken ct = default);

    Task<Organization?> GetEntityAsync(Guid identifier, bool includeDepartments = false, CancellationToken cancellationToken = default);
    Task<OrganizationProjection?> GetByIdentifierAsync(Guid identifier, CancellationToken ct = default);

    Task AddAsync(Organization organization, CancellationToken ct = default);

    void Delete(Organization organization);
}