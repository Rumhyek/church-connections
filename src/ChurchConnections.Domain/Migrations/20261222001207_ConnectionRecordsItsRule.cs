using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChurchConnections.Domain.Migrations
{
    /// <inheritdoc />
    public partial class ConnectionRecordsItsRule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RuleId",
                table: "Connections",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Connections_RuleId",
                table: "Connections",
                column: "RuleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Connections_Rules_RuleId",
                table: "Connections",
                column: "RuleId",
                principalTable: "Rules",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Connections_Rules_RuleId",
                table: "Connections");

            migrationBuilder.DropIndex(
                name: "IX_Connections_RuleId",
                table: "Connections");

            migrationBuilder.DropColumn(
                name: "RuleId",
                table: "Connections");
        }
    }
}
