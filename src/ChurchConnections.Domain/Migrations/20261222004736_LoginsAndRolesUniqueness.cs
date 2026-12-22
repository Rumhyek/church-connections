using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChurchConnections.Domain.Migrations
{
    /// <inheritdoc />
    public partial class LoginsAndRolesUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Roles_ChurchId_Name",
                table: "Roles");

            migrationBuilder.DropIndex(
                name: "IX_Logins_PersonId",
                table: "Logins");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_ChurchId_Name",
                table: "Roles",
                columns: new[] { "ChurchId", "Name" },
                unique: true,
                filter: "NOT \"IsDeleted\"");

            migrationBuilder.CreateIndex(
                name: "IX_Logins_PersonId",
                table: "Logins",
                column: "PersonId",
                unique: true,
                filter: "\"PersonId\" IS NOT NULL AND NOT \"IsDeleted\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Roles_ChurchId_Name",
                table: "Roles");

            migrationBuilder.DropIndex(
                name: "IX_Logins_PersonId",
                table: "Logins");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_ChurchId_Name",
                table: "Roles",
                columns: new[] { "ChurchId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Logins_PersonId",
                table: "Logins",
                column: "PersonId");
        }
    }
}
