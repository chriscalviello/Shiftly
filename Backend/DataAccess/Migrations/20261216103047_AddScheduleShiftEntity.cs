using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccess.Migrations
{
    public partial class AddScheduleShiftEntity : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ScheduleAssignments_Schedules_ScheduleId",
                table: "ScheduleAssignments");

            migrationBuilder.DropIndex(
                name: "IX_Schedules_DepartmentId",
                table: "Schedules");

            migrationBuilder.DropIndex(
                name: "IX_ScheduleAssignments_ScheduleId_EmployeeId_Date",
                table: "ScheduleAssignments");

            migrationBuilder.DropColumn(
                name: "Date",
                table: "ScheduleAssignments");

            migrationBuilder.DropColumn(
                name: "IsWorking",
                table: "ScheduleAssignments");

            migrationBuilder.RenameColumn(
                name: "ScheduleId",
                table: "ScheduleAssignments",
                newName: "ScheduleShiftId");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "DepartmentShifts",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "ScheduleShifts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Identifier = table.Column<Guid>(type: "TEXT", nullable: false),
                    Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    RequiredEmployees = table.Column<int>(type: "INTEGER", nullable: false),
                    ScheduleId = table.Column<int>(type: "INTEGER", nullable: false),
                    DepartmentShiftId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScheduleShifts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScheduleShifts_DepartmentShifts_DepartmentShiftId",
                        column: x => x.DepartmentShiftId,
                        principalTable: "DepartmentShifts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ScheduleShifts_Schedules_ScheduleId",
                        column: x => x.ScheduleId,
                        principalTable: "Schedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Schedules_DepartmentId_WeekStartDate",
                table: "Schedules",
                columns: new[] { "DepartmentId", "WeekStartDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleAssignments_ScheduleShiftId_EmployeeId",
                table: "ScheduleAssignments",
                columns: new[] { "ScheduleShiftId", "EmployeeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleShifts_DepartmentShiftId",
                table: "ScheduleShifts",
                column: "DepartmentShiftId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleShifts_Identifier",
                table: "ScheduleShifts",
                column: "Identifier",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleShifts_ScheduleId_Date_DepartmentShiftId",
                table: "ScheduleShifts",
                columns: new[] { "ScheduleId", "Date", "DepartmentShiftId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ScheduleAssignments_ScheduleShifts_ScheduleShiftId",
                table: "ScheduleAssignments",
                column: "ScheduleShiftId",
                principalTable: "ScheduleShifts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ScheduleAssignments_ScheduleShifts_ScheduleShiftId",
                table: "ScheduleAssignments");

            migrationBuilder.DropTable(
                name: "ScheduleShifts");

            migrationBuilder.DropIndex(
                name: "IX_Schedules_DepartmentId_WeekStartDate",
                table: "Schedules");

            migrationBuilder.DropIndex(
                name: "IX_ScheduleAssignments_ScheduleShiftId_EmployeeId",
                table: "ScheduleAssignments");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "DepartmentShifts");

            migrationBuilder.RenameColumn(
                name: "ScheduleShiftId",
                table: "ScheduleAssignments",
                newName: "ScheduleId");

            migrationBuilder.AddColumn<DateOnly>(
                name: "Date",
                table: "ScheduleAssignments",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<bool>(
                name: "IsWorking",
                table: "ScheduleAssignments",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Schedules_DepartmentId",
                table: "Schedules",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleAssignments_ScheduleId_EmployeeId_Date",
                table: "ScheduleAssignments",
                columns: new[] { "ScheduleId", "EmployeeId", "Date" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ScheduleAssignments_Schedules_ScheduleId",
                table: "ScheduleAssignments",
                column: "ScheduleId",
                principalTable: "Schedules",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
