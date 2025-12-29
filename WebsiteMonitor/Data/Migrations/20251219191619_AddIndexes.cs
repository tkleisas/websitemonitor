using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebsiteMonitor.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Websites_IsActive",
                table: "Websites",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_WebsiteChecks_CheckedAt",
                table: "WebsiteChecks",
                column: "CheckedAt");

            migrationBuilder.CreateIndex(
                name: "IX_WebsiteChecks_Status",
                table: "WebsiteChecks",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Users_IsActive_Role",
                table: "Users",
                columns: new[] { "IsActive", "Role" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Websites_IsActive",
                table: "Websites");

            migrationBuilder.DropIndex(
                name: "IX_WebsiteChecks_CheckedAt",
                table: "WebsiteChecks");

            migrationBuilder.DropIndex(
                name: "IX_WebsiteChecks_Status",
                table: "WebsiteChecks");

            migrationBuilder.DropIndex(
                name: "IX_Users_IsActive_Role",
                table: "Users");
        }
    }
}
