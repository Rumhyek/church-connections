using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChurchConnections.Domain.Migrations
{
    /// <inheritdoc />
    public partial class PersonBirthDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "BirthDate",
                table: "Persons",
                type: "date",
                nullable: true);

            migrationBuilder.InsertData(
                table: "StandardImportFieldLookup",
                columns: new[] { "Id", "Name" },
                values: new object[] { 10, "BirthDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "StandardImportFieldLookup",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DropColumn(
                name: "BirthDate",
                table: "Persons");
        }
    }
}
