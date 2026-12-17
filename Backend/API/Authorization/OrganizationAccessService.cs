
using System.Security.Claims;
using DataAccess;
using DataAccess.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace API.Authorization;

public class OrganizationAccessService : IOrganizationAccessService
{
    private readonly AppDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;

    public OrganizationAccessService(
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    public async Task<bool> CanAccessOrganizationAsync(
        ClaimsPrincipal principal,
        Guid organizationIdentifier,
        CancellationToken ct = default)
    {
        var user = await _userManager.GetUserAsync(principal);

        if (user is null)
            return false;

        if (await _userManager.IsInRoleAsync(user, "Admin"))
            return true;

        if (user.OrganizationId is null)
            return false;

        return await _dbContext.Organizations.AnyAsync(
            organization =>
                organization.Identifier == organizationIdentifier &&
                organization.Id == user.OrganizationId,
            ct);
    }

    public async Task<bool> CanAccessDepartmentAsync(
        ClaimsPrincipal principal,
        Guid departmentIdentifier,
        CancellationToken ct = default)
    {
        var user = await _userManager.GetUserAsync(principal);

        if (user is null)
            return false;

        if (await _userManager.IsInRoleAsync(user, "Admin"))
            return true;

        if (user.OrganizationId is null)
            return false;

        return await _dbContext.Departments.AnyAsync(
            department =>
                department.Identifier == departmentIdentifier &&
                department.OrganizationId == user.OrganizationId,
            ct);
    }

    public async Task<bool> IsAdminAsync(ClaimsPrincipal principal)
    {
        var user = await _userManager.GetUserAsync(principal);
        return user is not null &&
               await _userManager.IsInRoleAsync(user, "Admin");
    }

    public async Task<Guid?> GetAccessibleOrganizationIdentifierAsync(
        ClaimsPrincipal principal,
        CancellationToken ct = default)
    {
        var user = await _userManager.GetUserAsync(principal);

        if (user?.OrganizationId is null)
            return null;

        return await _dbContext.Organizations
            .Where(o => o.Id == user.OrganizationId)
            .Select(o => (Guid?)o.Identifier)
            .FirstOrDefaultAsync(ct);
    }
}
