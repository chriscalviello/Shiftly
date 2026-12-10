using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccess.Migrations
{
    public partial class RemoveEmployeeContract : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Employees_EmploymentContract_EmploymentContractId",
                table: "Employees");

            migrationBuilder.DropTable(
                name: "EmploymentContract");

            migrationBuilder.DropIndex(
                name: "IX_Employees_EmploymentContractId",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "EmploymentContractId",
                table: "Employees");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "EmploymentContractId",
                table: "Employees",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "EmploymentContract",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ContractedHoursPerWeek = table.Column<int>(type: "INTEGER", nullable: false),
                    EmploymentType = table.Column<int>(type: "INTEGER", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    HourlyRate = table.Column<decimal>(type: "TEXT", nullable: true),
                    StartDate = table.Column<DateOnly>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmploymentContract", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Employees_EmploymentContractId",
                table: "Employees",
                column: "EmploymentContractId");

            migrationBuilder.AddForeignKey(
                name: "FK_Employees_EmploymentContract_EmploymentContractId",
                table: "Employees",
                column: "EmploymentContractId",
                principalTable: "EmploymentContract",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
