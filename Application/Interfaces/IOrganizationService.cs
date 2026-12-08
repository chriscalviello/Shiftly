using Application.DTOs;

namespace Application.Interfaces
{
	public interface IOrganizationService
	{
        Task<PagedResult<OrganizationDto>> GetAllOrganizationsAsync(int page, int pageSize, CancellationToken ct);
        Task<OrganizationDto> GetByIdentifierAsync(Guid identifier, CancellationToken ct);
        Task<Guid> CreateOrganizationAsync(CreateOrganizationRequest request, CancellationToken ct = default);
        Task UpdateOrganizationAsync(Guid identifier, UpdateOrganizationRequest request, CancellationToken ct = default);
        Task DeleteOrganizationAsync(Guid identifier, CancellationToken ct = default);
    }
}

