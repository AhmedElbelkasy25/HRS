using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddIndexForEmloyeeName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EmployeeNameKey",
                table: "AspNetUsers",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_EmployeeNameKey",
                table: "AspNetUsers",
                column: "EmployeeNameKey",
                unique: true,
                filter: "[Discriminator] = N'Employee' AND [EmployeeNameKey] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_EmployeeNameKey",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "EmployeeNameKey",
                table: "AspNetUsers");
        }
    }
}
