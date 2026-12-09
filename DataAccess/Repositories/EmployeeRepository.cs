using Domain.Entities;
using Domain.Interfaces;
using Domain.Projections;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly AppDbContext _context;

        public EmployeeRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(Employee employee, CancellationToken ct = default)
        {
            await _context.Employees.AddAsync(employee, ct);
        }

        public void Delete(Employee employee) => _context.Employees.Remove(employee);

        public async Task<Employee?> GetEntityAsync(Guid identifier, CancellationToken ct = default)
        {
            return await _context.Employees
                .FirstOrDefaultAsync(g => g.Identifier == identifier, ct);
        }

        public async Task<EmployeeProjection?> GetByIdentifierAsync(Guid identifier, CancellationToken ct = default)
        {
            return await _context.Employees
                .AsNoTracking()
                .Select(cs => new EmployeeProjection(
                    cs.Identifier,
                    cs.FirstName,
                    cs.LastName
                ))
                .FirstOrDefaultAsync(ct);
        }

        public async Task<(IReadOnlyList<EmployeeProjection> Items, int Total)> GetPagedAsync(int page, int pageSize, CancellationToken ct = default)
        {
            var query = _context.Employees
                .AsNoTracking()
                .Select(o => new EmployeeProjection
                (
                    o.Identifier,
                    o.FirstName,
                    o.LastName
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

