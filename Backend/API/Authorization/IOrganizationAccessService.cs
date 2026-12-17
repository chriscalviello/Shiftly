
using System.Security.Claims;

namespace API.Authorization;

public interface IOrganizationAccessService
{
    Task<bool> CanAccessOrganizationAsync(
        ClaimsPrincipal user,
        Guid organizationIdentifier,
        CancellationToken ct = default);

    Task<bool> CanAccessDepartmentAsync(
        ClaimsPrincipal user,
        Guid departmentIdentifier,
        CancellationToken ct = default);

    Task<bool> IsAdminAsync(ClaimsPrincipal user);

    Task<Guid?> GetAccessibleOrganizationIdentifierAsync(
        ClaimsPrincipal user,
        CancellationToken ct = default);
}
