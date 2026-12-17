using Domain.Entities;
using Domain.Interfaces;
using Domain.Projections;
using Microsoft.EntityFrameworkCore;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace DataAccess.Repositories
{
	public class OrganizationRepository : IOrganizationRepository
	{
        private readonly AppDbContext _context;

        public OrganizationRepository(AppDbContext context)
		{
            _context = context;
        }

        public async Task AddAsync(Organization organization, CancellationToken ct = default)
        {
            await _context.Organizations.AddAsync(organization, ct);
        }

        public void Delete(Organization organization) => _context.Organizations.Remove(organization);

        public async Task<Organization?> GetEntityAsync(Guid identifier, bool includeDepartments = false, CancellationToken ct = default)
        {
            var query = _context.Organizations.AsTracking();

            if (includeDepartments)
            {
                query = query.Include(c => c.Departments);
            }

            return await query
                .FirstOrDefaultAsync(g => g.Identifier == identifier, ct);
        }

        public async Task<OrganizationProjection?> GetByIdentifierAsync(Guid identifier, CancellationToken ct = default)
        {
            return await _context.Organizations
                .AsNoTracking()
                .Where(o => o.Identifier == identifier)
                .Select(cs => new OrganizationProjection(
                    cs.Identifier,
                    cs.Name
                ))
                .FirstOrDefaultAsync(ct);
        }

        public async Task<(IReadOnlyList<OrganizationProjection> Items, int Total)> GetPagedAsync(int page, int pageSize, CancellationToken ct = default)
        {
            var query = _context.Organizations
                .AsNoTracking()
                .Select(o => new OrganizationProjection
                (
                    o.Identifier,
                    o.Name
                ));

            var total = await query.CountAsync(ct);

            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            return (items, total);
        }
    }
}

