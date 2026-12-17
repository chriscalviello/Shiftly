
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using DataAccess.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace DataAccess
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public DbSet<Organization> Organizations => Set<Organization>();
        public DbSet<Department> Departments => Set<Department>();
        public DbSet<DepartmentShift> DepartmentShifts => Set<DepartmentShift>();
        public DbSet<Employee> Employees => Set<Employee>();
        public DbSet<Schedule> Schedules => Set<Schedule>();
        public DbSet<ScheduleShift> ScheduleShifts => Set<ScheduleShift>();
        public DbSet<ScheduleAssignment> ScheduleAssignments => Set<ScheduleAssignment>();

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

                entity.HasMany(d => d.Employees)
                    .WithOne(e => e.Department)
                    .HasForeignKey("DepartmentId")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.Navigation(o => o.Employees)
                    .HasField("_employees")
                    .UsePropertyAccessMode(PropertyAccessMode.Field);

                entity.HasMany(d => d.Shifts)
                    .WithOne(e => e.Department)
                    .HasForeignKey("DepartmentId")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.Navigation(o => o.Shifts)
                    .HasField("_shifts")
                    .UsePropertyAccessMode(PropertyAccessMode.Field);
            });

            modelBuilder.Entity<DepartmentShift>(entity =>
            {
                entity.HasKey(s => s.Id);

                entity.HasIndex(s => s.Identifier).IsUnique();

                entity.Property(s => s.Identifier).IsRequired();

                entity.HasOne(s => s.Department)
                    .WithMany(d => d.Shifts)
                    .HasForeignKey(s => s.DepartmentId)
                    .OnDelete(DeleteBehavior.Cascade);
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
            });

            modelBuilder.Entity<Schedule>(entity =>
            {
                entity.HasKey(s => s.Id);

                entity.HasIndex(s => s.Identifier)
                    .IsUnique();

                entity.Property(s => s.Identifier)
                    .IsRequired();

                entity.HasOne(s => s.Department)
                    .WithMany()
                    .HasForeignKey(s => s.DepartmentId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(s => new { s.DepartmentId, s.WeekStartDate })
                    .IsUnique();
            });

            modelBuilder.Entity<ScheduleShift>(entity =>
            {
                entity.HasKey(s => s.Id);

                entity.HasIndex(s => s.Identifier).IsUnique();
                entity.Property(s => s.Identifier).IsRequired();

                entity.HasOne(s => s.Schedule)
                    .WithMany(s => s.Shifts)
                    .HasForeignKey(s => s.ScheduleId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(s => s.DepartmentShift)
                    .WithMany()
                    .HasForeignKey(s => s.DepartmentShiftId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(s => new { s.ScheduleId, s.Date, s.DepartmentShiftId })
                    .IsUnique();
            });

            modelBuilder.Entity<ScheduleAssignment>(entity =>
            {
                entity.HasKey(a => a.Id);

                entity.HasIndex(a => a.Identifier).IsUnique();
                entity.Property(a => a.Identifier).IsRequired();

                entity.HasOne(a => a.ScheduleShift)
                    .WithMany(s => s.Assignments)
                    .HasForeignKey(a => a.ScheduleShiftId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(a => a.Employee)
                    .WithMany()
                    .HasForeignKey(a => a.EmployeeId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(a => new { a.ScheduleShiftId, a.EmployeeId })
                    .IsUnique();
            });

            modelBuilder.Entity<ApplicationUser>(entity =>
            {
                entity.HasOne(u => u.Organization)
                    .WithMany()
                    .HasForeignKey(u => u.OrganizationId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(u => u.OrganizationId);
            });
        }
    }
}
