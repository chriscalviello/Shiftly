using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccess.Migrations
{
    public partial class RemoveUniqueIndexOnWeeklySchedule : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Schedules_DepartmentId_WeekStartDate",
                table: "Schedules");

            migrationBuilder.CreateIndex(
                name: "IX_Schedules_DepartmentId",
                table: "Schedules",
                column: "DepartmentId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Schedules_DepartmentId",
                table: "Schedules");

            migrationBuilder.CreateIndex(
                name: "IX_Schedules_DepartmentId_WeekStartDate",
                table: "Schedules",
                columns: new[] { "DepartmentId", "WeekStartDate" },
                unique: true);
        }
    }
}
