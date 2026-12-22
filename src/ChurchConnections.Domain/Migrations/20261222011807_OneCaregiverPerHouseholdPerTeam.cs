using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChurchConnections.Domain.Migrations
{
    /// <inheritdoc />
    public partial class OneCaregiverPerHouseholdPerTeam : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_StandingAssignments_TeamId_HouseholdId",
                table: "StandingAssignments",
                columns: new[] { "TeamId", "HouseholdId" },
                unique: true,
                filter: "\"HouseholdId\" IS NOT NULL AND NOT \"IsDeleted\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StandingAssignments_TeamId_HouseholdId",
                table: "StandingAssignments");
        }
    }
}
