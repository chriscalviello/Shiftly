using DataAccess;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccess.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261223000000_InitialSqlServer")]
    public partial class InitialSqlServer : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE [Organizations] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Organizations] PRIMARY KEY,
                    [Identifier] uniqueidentifier NOT NULL,
                    [Name] nvarchar(200) NOT NULL
                );
                CREATE UNIQUE INDEX [IX_Organizations_Identifier] ON [Organizations] ([Identifier]);

                CREATE TABLE [Departments] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Departments] PRIMARY KEY,
                    [Identifier] uniqueidentifier NOT NULL,
                    [Name] nvarchar(200) NOT NULL,
                    [OrganizationId] int NOT NULL,
                    CONSTRAINT [FK_Departments_Organizations_OrganizationId]
                        FOREIGN KEY ([OrganizationId]) REFERENCES [Organizations] ([Id]) ON DELETE CASCADE
                );
                CREATE UNIQUE INDEX [IX_Departments_Identifier] ON [Departments] ([Identifier]);
                CREATE UNIQUE INDEX [IX_Departments_OrganizationId_Name] ON [Departments] ([OrganizationId], [Name]);

                CREATE TABLE [DepartmentShifts] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_DepartmentShifts] PRIMARY KEY,
                    [DepartmentId] int NOT NULL,
                    [EndTime] time NOT NULL,
                    [Identifier] uniqueidentifier NOT NULL,
                    [IsActive] bit NOT NULL,
                    [StartTime] time NOT NULL,
                    CONSTRAINT [FK_DepartmentShifts_Departments_DepartmentId]
                        FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE CASCADE
                );
                CREATE UNIQUE INDEX [IX_DepartmentShifts_Identifier] ON [DepartmentShifts] ([Identifier]);
                CREATE INDEX [IX_DepartmentShifts_DepartmentId] ON [DepartmentShifts] ([DepartmentId]);

                CREATE TABLE [Employees] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Employees] PRIMARY KEY,
                    [DepartmentId] int NOT NULL,
                    [FirstName] nvarchar(100) NOT NULL,
                    [Identifier] uniqueidentifier NOT NULL,
                    [LastName] nvarchar(100) NOT NULL,
                    CONSTRAINT [FK_Employees_Departments_DepartmentId]
                        FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE CASCADE
                );
                CREATE UNIQUE INDEX [IX_Employees_Identifier] ON [Employees] ([Identifier]);
                CREATE INDEX [IX_Employees_DepartmentId] ON [Employees] ([DepartmentId]);

                CREATE TABLE [Schedules] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Schedules] PRIMARY KEY,
                    [DepartmentId] int NOT NULL,
                    [Identifier] uniqueidentifier NOT NULL,
                    [WeekStartDate] date NOT NULL,
                    CONSTRAINT [FK_Schedules_Departments_DepartmentId]
                        FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE CASCADE
                );
                CREATE UNIQUE INDEX [IX_Schedules_Identifier] ON [Schedules] ([Identifier]);
                CREATE UNIQUE INDEX [IX_Schedules_DepartmentId_WeekStartDate] ON [Schedules] ([DepartmentId], [WeekStartDate]);

                CREATE TABLE [ScheduleShifts] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_ScheduleShifts] PRIMARY KEY,
                    [Date] date NOT NULL,
                    [DepartmentShiftId] int NOT NULL,
                    [Identifier] uniqueidentifier NOT NULL,
                    [RequiredEmployees] int NOT NULL,
                    [ScheduleId] int NOT NULL,
                    CONSTRAINT [FK_ScheduleShifts_DepartmentShifts_DepartmentShiftId]
                        FOREIGN KEY ([DepartmentShiftId]) REFERENCES [DepartmentShifts] ([Id]) ON DELETE NO ACTION,
                    CONSTRAINT [FK_ScheduleShifts_Schedules_ScheduleId]
                        FOREIGN KEY ([ScheduleId]) REFERENCES [Schedules] ([Id]) ON DELETE CASCADE
                );
                CREATE UNIQUE INDEX [IX_ScheduleShifts_Identifier] ON [ScheduleShifts] ([Identifier]);
                CREATE UNIQUE INDEX [IX_ScheduleShifts_ScheduleId_Date_DepartmentShiftId]
                    ON [ScheduleShifts] ([ScheduleId], [Date], [DepartmentShiftId]);
                CREATE INDEX [IX_ScheduleShifts_DepartmentShiftId] ON [ScheduleShifts] ([DepartmentShiftId]);

                CREATE TABLE [ScheduleAssignments] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_ScheduleAssignments] PRIMARY KEY,
                    [EmployeeId] int NOT NULL,
                    [Identifier] uniqueidentifier NOT NULL,
                    [ScheduleShiftId] int NOT NULL,
                    CONSTRAINT [FK_ScheduleAssignments_Employees_EmployeeId]
                        FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION,
                    CONSTRAINT [FK_ScheduleAssignments_ScheduleShifts_ScheduleShiftId]
                        FOREIGN KEY ([ScheduleShiftId]) REFERENCES [ScheduleShifts] ([Id]) ON DELETE CASCADE
                );
                CREATE UNIQUE INDEX [IX_ScheduleAssignments_Identifier] ON [ScheduleAssignments] ([Identifier]);
                CREATE UNIQUE INDEX [IX_ScheduleAssignments_ScheduleShiftId_EmployeeId]
                    ON [ScheduleAssignments] ([ScheduleShiftId], [EmployeeId]);
                CREATE INDEX [IX_ScheduleAssignments_EmployeeId] ON [ScheduleAssignments] ([EmployeeId]);

                CREATE TABLE [AspNetRoles] (
                    [Id] nvarchar(450) NOT NULL CONSTRAINT [PK_AspNetRoles] PRIMARY KEY,
                    [ConcurrencyStamp] nvarchar(max) NULL,
                    [Name] nvarchar(256) NULL,
                    [NormalizedName] nvarchar(256) NULL
                );
                CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;

                CREATE TABLE [AspNetUsers] (
                    [Id] nvarchar(450) NOT NULL CONSTRAINT [PK_AspNetUsers] PRIMARY KEY,
                    [AccessFailedCount] int NOT NULL,
                    [ConcurrencyStamp] nvarchar(max) NULL,
                    [Email] nvarchar(256) NULL,
                    [EmailConfirmed] bit NOT NULL,
                    [LockoutEnabled] bit NOT NULL,
                    [LockoutEnd] datetimeoffset NULL,
                    [NormalizedEmail] nvarchar(256) NULL,
                    [NormalizedUserName] nvarchar(256) NULL,
                    [OrganizationId] int NULL,
                    [PasswordHash] nvarchar(max) NULL,
                    [PhoneNumber] nvarchar(max) NULL,
                    [PhoneNumberConfirmed] bit NOT NULL,
                    [SecurityStamp] nvarchar(max) NULL,
                    [TwoFactorEnabled] bit NOT NULL,
                    [UserName] nvarchar(256) NULL,
                    CONSTRAINT [FK_AspNetUsers_Organizations_OrganizationId]
                        FOREIGN KEY ([OrganizationId]) REFERENCES [Organizations] ([Id]) ON DELETE NO ACTION
                );
                CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
                CREATE INDEX [IX_AspNetUsers_OrganizationId] ON [AspNetUsers] ([OrganizationId]);
                CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;

                CREATE TABLE [AspNetRoleClaims] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY,
                    [ClaimType] nvarchar(max) NULL,
                    [ClaimValue] nvarchar(max) NULL,
                    [RoleId] nvarchar(450) NOT NULL,
                    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId]
                        FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
                );
                CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);

                CREATE TABLE [AspNetUserClaims] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY,
                    [ClaimType] nvarchar(max) NULL,
                    [ClaimValue] nvarchar(max) NULL,
                    [UserId] nvarchar(450) NOT NULL,
                    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId]
                        FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
                );
                CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);

                CREATE TABLE [AspNetUserLogins] (
                    [LoginProvider] nvarchar(128) NOT NULL,
                    [ProviderKey] nvarchar(128) NOT NULL,
                    [ProviderDisplayName] nvarchar(max) NULL,
                    [UserId] nvarchar(450) NOT NULL,
                    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
                    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId]
                        FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
                );
                CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);

                CREATE TABLE [AspNetUserRoles] (
                    [UserId] nvarchar(450) NOT NULL,
                    [RoleId] nvarchar(450) NOT NULL,
                    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
                    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId]
                        FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
                    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId]
                        FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
                );
                CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);

                CREATE TABLE [AspNetUserTokens] (
                    [UserId] nvarchar(450) NOT NULL,
                    [LoginProvider] nvarchar(128) NOT NULL,
                    [Name] nvarchar(128) NOT NULL,
                    [Value] nvarchar(max) NULL,
                    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
                    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId]
                        FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
                );
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TABLE [AspNetUserTokens];
                DROP TABLE [AspNetUserRoles];
                DROP TABLE [AspNetUserLogins];
                DROP TABLE [AspNetUserClaims];
                DROP TABLE [AspNetRoleClaims];
                DROP TABLE [AspNetUsers];
                DROP TABLE [AspNetRoles];
                DROP TABLE [ScheduleAssignments];
                DROP TABLE [ScheduleShifts];
                DROP TABLE [Schedules];
                DROP TABLE [Employees];
                DROP TABLE [DepartmentShifts];
                DROP TABLE [Departments];
                DROP TABLE [Organizations];
                """);
        }
    }
}