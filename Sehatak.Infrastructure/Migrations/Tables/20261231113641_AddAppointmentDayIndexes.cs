using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class AddAppointmentDayIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_appointments_fk_doctor_id_creation_date",
                table: "appointments",
                columns: new[] { "fk_doctor_id", "creation_date" });

            migrationBuilder.CreateIndex(
                name: "ix_appointments_fk_doctor_id_fee_paid_on",
                table: "appointments",
                columns: new[] { "fk_doctor_id", "fee_paid_on" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_appointments_fk_doctor_id_creation_date",
                table: "appointments");

            migrationBuilder.DropIndex(
                name: "ix_appointments_fk_doctor_id_fee_paid_on",
                table: "appointments");
        }
    }
}
