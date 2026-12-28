using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class AddFollowUpsAndRuleTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "visit_type",
                table: "automation_rules",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "fk_source_appointment_id",
                table: "appointments",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_appointments_fk_source_appointment_id",
                table: "appointments",
                column: "fk_source_appointment_id");

            migrationBuilder.AddForeignKey(
                name: "fk_appointments_appointments_fk_source_appointment_id",
                table: "appointments",
                column: "fk_source_appointment_id",
                principalTable: "appointments",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_appointments_appointments_fk_source_appointment_id",
                table: "appointments");

            migrationBuilder.DropIndex(
                name: "ix_appointments_fk_source_appointment_id",
                table: "appointments");

            migrationBuilder.DropColumn(
                name: "visit_type",
                table: "automation_rules");

            migrationBuilder.DropColumn(
                name: "fk_source_appointment_id",
                table: "appointments");
        }
    }
}
