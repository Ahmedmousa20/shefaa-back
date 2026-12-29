using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class AllowPatientsToShareMobile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_patients_fk_doctor_id_mobile",
                table: "patients");

            migrationBuilder.CreateIndex(
                name: "ix_patients_fk_doctor_id_mobile",
                table: "patients",
                columns: new[] { "fk_doctor_id", "mobile" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_patients_fk_doctor_id_mobile",
                table: "patients");

            migrationBuilder.CreateIndex(
                name: "ix_patients_fk_doctor_id_mobile",
                table: "patients",
                columns: new[] { "fk_doctor_id", "mobile" },
                unique: true);
        }
    }
}
