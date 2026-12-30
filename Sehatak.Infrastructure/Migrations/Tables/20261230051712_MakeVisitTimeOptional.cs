using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class MakeVisitTimeOptional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_appointments_reserved_slot",
                table: "appointments");

            migrationBuilder.AlterColumn<TimeOnly>(
                name: "time_slot",
                table: "appointments",
                type: "time without time zone",
                nullable: true,
                oldClrType: typeof(TimeOnly),
                oldType: "time without time zone");

            // These hold the hour the booking was made, not a time that the patient chose
            migrationBuilder.Sql("UPDATE appointments SET time_slot = NULL WHERE NOT reserves_slot;");

            migrationBuilder.DropColumn(
                name: "reserves_slot",
                table: "appointments");

            migrationBuilder.CreateIndex(
                name: "ux_appointments_reserved_slot",
                table: "appointments",
                columns: new[] { "fk_branch_id", "appointment_date", "time_slot" },
                unique: true,
                filter: "status NOT IN (5, 6)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_appointments_reserved_slot",
                table: "appointments");

            migrationBuilder.AddColumn<bool>(
                name: "reserves_slot",
                table: "appointments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE appointments
                SET reserves_slot = time_slot IS NOT NULL,
                    time_slot = COALESCE(time_slot, date_trunc('minute', creation_date AT TIME ZONE 'Africa/Cairo')::time);
                """);

            migrationBuilder.AlterColumn<TimeOnly>(
                name: "time_slot",
                table: "appointments",
                type: "time without time zone",
                nullable: false,
                defaultValue: new TimeOnly(0, 0, 0),
                oldClrType: typeof(TimeOnly),
                oldType: "time without time zone",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_appointments_reserved_slot",
                table: "appointments",
                columns: new[] { "fk_branch_id", "appointment_date", "time_slot" },
                unique: true,
                filter: "reserves_slot AND status NOT IN (5, 6)");
        }
    }
}
