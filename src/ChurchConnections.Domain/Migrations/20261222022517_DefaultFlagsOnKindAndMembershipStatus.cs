using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChurchConnections.Domain.Migrations
{
    /// <inheritdoc />
    public partial class DefaultFlagsOnKindAndMembershipStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsInNewRule",
                table: "MembershipStatuses",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDefault",
                table: "Kinds",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // The rows every church was seeded with are found one last time by their names and flagged, so a church that
            // has not renamed them keeps what it had.
            migrationBuilder.Sql("UPDATE \"MembershipStatuses\" SET \"IsInNewRule\" = TRUE WHERE \"Name\" IN ('Member', 'Regular attender');");
            migrationBuilder.Sql("UPDATE \"Kinds\" SET \"IsDefault\" = TRUE WHERE \"Name\" = 'Visit';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsInNewRule",
                table: "MembershipStatuses");

            migrationBuilder.DropColumn(
                name: "IsDefault",
                table: "Kinds");
        }
    }
}
