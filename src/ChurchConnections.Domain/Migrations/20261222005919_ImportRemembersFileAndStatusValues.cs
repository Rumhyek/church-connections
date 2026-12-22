using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ChurchConnections.Domain.Migrations
{
    /// <inheritdoc />
    public partial class ImportRemembersFileAndStatusValues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ImportColumnMappings_OneTarget",
                table: "ImportColumnMappings");

            migrationBuilder.AddColumn<string>(
                name: "FileName",
                table: "ImportRuns",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ImportMembershipStatusValues",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChurchId = table.Column<int>(type: "integer", nullable: false),
                    SourceSystemId = table.Column<int>(type: "integer", nullable: false),
                    SourceValue = table.Column<string>(type: "text", nullable: false),
                    MembershipStatusId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportMembershipStatusValues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportMembershipStatusValues_Churches_ChurchId",
                        column: x => x.ChurchId,
                        principalTable: "Churches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImportMembershipStatusValues_MembershipStatuses_MembershipS~",
                        column: x => x.MembershipStatusId,
                        principalTable: "MembershipStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImportMembershipStatusValues_SourceSystems_SourceSystemId",
                        column: x => x.SourceSystemId,
                        principalTable: "SourceSystems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_ImportColumnMappings_AtMostOneTarget",
                table: "ImportColumnMappings",
                sql: "\"StandardField\" IS NULL OR \"CustomFieldDefinitionId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ImportMembershipStatusValues_ChurchId",
                table: "ImportMembershipStatusValues",
                column: "ChurchId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportMembershipStatusValues_MembershipStatusId",
                table: "ImportMembershipStatusValues",
                column: "MembershipStatusId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportMembershipStatusValues_SourceSystemId_SourceValue",
                table: "ImportMembershipStatusValues",
                columns: new[] { "SourceSystemId", "SourceValue" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImportMembershipStatusValues");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ImportColumnMappings_AtMostOneTarget",
                table: "ImportColumnMappings");

            migrationBuilder.DropColumn(
                name: "FileName",
                table: "ImportRuns");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ImportColumnMappings_OneTarget",
                table: "ImportColumnMappings",
                sql: "(\"StandardField\" IS NULL) <> (\"CustomFieldDefinitionId\" IS NULL)");
        }
    }
}
