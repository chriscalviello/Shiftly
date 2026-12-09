using Domain.Entities;
using Domain.Interfaces;
using Domain.Projections;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories
{
    public class DepartmentRepository : IDepartmentRepository
    {
        private readonly AppDbContext _context;

        public DepartmentRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(Department department, CancellationToken ct = default)
        {
            await _context.Departments.AddAsync(department, ct);
        }

        public void Delete(Department department) => _context.Departments.Remove(department);

        public async Task<Department?> GetEntityAsync(Guid identifier, bool includeEmployees = false, CancellationToken ct = default)
        {
            var query = _context.Departments.AsTracking();

            if (includeEmployees)
            {
                query = query.Include(c => c.Employees);
            }

            return await query
                .FirstOrDefaultAsync(g => g.Identifier == identifier, ct);
        }

        public async Task<DepartmentProjection?> GetByIdentifierAsync(Guid identifier, CancellationToken ct = default)
        {
            return await _context.Departments
                .AsNoTracking()
                .Select(cs => new DepartmentProjection(
                    cs.Identifier,
                    cs.Name
                ))
                .FirstOrDefaultAsync(ct);
        }

        public async Task<(IReadOnlyList<DepartmentProjection> Items, int Total)> GetPagedAsync(int page, int pageSize, CancellationToken ct = default)
        {
            var query = _context.Departments
                .AsNoTracking()
                .Select(o => new DepartmentProjection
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

