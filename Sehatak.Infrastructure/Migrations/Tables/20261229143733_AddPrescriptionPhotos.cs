using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class AddPrescriptionPhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<List<string>>(
                name: "photos",
                table: "prescriptions",
                type: "text[]",
                nullable: false,
                // For the rows that are already there
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<List<string>>(
                name: "previous_photos",
                table: "prescription_changes",
                type: "text[]",
                nullable: false,
                // For the rows that are already there
                defaultValueSql: "'{}'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "photos",
                table: "prescriptions");

            migrationBuilder.DropColumn(
                name: "previous_photos",
                table: "prescription_changes");
        }
    }
}
