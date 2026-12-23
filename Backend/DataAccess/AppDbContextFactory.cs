using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DataAccess
{
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            // A provider-only placeholder is sufficient for EF design-time model creation.
            // No connection is opened when scaffolding migrations.
            var connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING")
                               ?? "Server=localhost;Database=Shiftly;User Id=sa;Password=NotARealPassword123!;TrustServerCertificate=True;Encrypt=True";

            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            optionsBuilder.UseSqlServer(connectionString);

            return new AppDbContext(optionsBuilder.Options);
        }
    }
}