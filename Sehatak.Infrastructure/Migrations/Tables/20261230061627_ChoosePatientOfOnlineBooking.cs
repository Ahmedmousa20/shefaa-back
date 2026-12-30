using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class ChoosePatientOfOnlineBooking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "fk_patient_id",
                table: "appointments",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<string>(
                name: "booked_mobile",
                table: "appointments",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "booked_name",
                table: "appointments",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "booked_whatsapp_opt_in",
                table: "appointments",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // As before this migration: a booking that waits for an answer goes to the oldest file with its mobile
            migrationBuilder.Sql("""
                UPDATE appointments a
                SET fk_patient_id = (SELECT min(p.id) FROM patients p WHERE p.fk_doctor_id = a.fk_doctor_id AND p.mobile = a.booked_mobile)
                WHERE a.fk_patient_id IS NULL;
                """);

            migrationBuilder.DropColumn(
                name: "booked_mobile",
                table: "appointments");

            migrationBuilder.DropColumn(
                name: "booked_name",
                table: "appointments");

            migrationBuilder.DropColumn(
                name: "booked_whatsapp_opt_in",
                table: "appointments");

            migrationBuilder.AlterColumn<int>(
                name: "fk_patient_id",
                table: "appointments",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);
        }
    }
}
