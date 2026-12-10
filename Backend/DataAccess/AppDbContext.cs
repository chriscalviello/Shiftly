
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DataAccess
{
    public class AppDbContext : DbContext
    {
        public DbSet<Organization> Organizations => Set<Organization>();
        public DbSet<Department> Departments => Set<Department>();
        public DbSet<Employee> Employees => Set<Employee>();

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Organization>(entity =>
            {
                entity.HasKey(o => o.Id);

                entity.Property(o => o.Identifier)
                    .IsRequired();

                entity.HasIndex(o => o.Identifier)
                    .IsUnique();

                entity.Property(o => o.Name)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.HasMany(o => o.Departments)
                    .WithOne(d => d.Organization)
                    .HasForeignKey("OrganizationId")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.Navigation(o => o.Departments)
                    .HasField("_departments")
                    .UsePropertyAccessMode(PropertyAccessMode.Field);
            });

            modelBuilder.Entity<Department>(entity =>
            {
                entity.HasKey(d => d.Id);

                entity.Property(d => d.Identifier)
                    .IsRequired();

                entity.HasIndex(d => d.Identifier)
                    .IsUnique();

                entity.Property(d => d.Name)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(d => d.OrganizationId)
                    .IsRequired();

                entity.HasIndex(d => new { d.OrganizationId, d.Name })
                    .IsUnique();

                entity.Navigation(d => d.Employees)
                    .HasField("_employees")
                    .UsePropertyAccessMode(PropertyAccessMode.Field);
            });

            modelBuilder.Entity<Employee>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd();

                entity.Property(e => e.Identifier)
                    .IsRequired();

                entity.HasIndex(e => e.Identifier)
                    .IsUnique();

                entity.Property(e => e.FirstName)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.LastName)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.DepartmentId)
                    .IsRequired();

                entity.HasOne(e => e.Department)
                    .WithMany(d => d.Employees)
                    .HasForeignKey(e => e.DepartmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
