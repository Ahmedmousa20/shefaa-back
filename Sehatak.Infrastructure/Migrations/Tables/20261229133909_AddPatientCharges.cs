using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class AddPatientCharges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "fee_paid_on",
                table: "appointments",
                type: "date",
                nullable: true);

            // The day wasn't stored before. The closest is the day of the appointment, or the last change
            // for a fee that was paid ahead of its appointment. 1 = paid
            migrationBuilder.Sql("""
                UPDATE appointments
                SET fee_paid_on = LEAST(appointment_date,
                    (COALESCE(last_update_date, creation_date) AT TIME ZONE 'Africa/Cairo')::date)
                WHERE payment_status = 1;
                """);

            migrationBuilder.CreateTable(
                name: "patient_charges",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    fk_patient_id = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    charge_date = table.Column<DateOnly>(type: "date", nullable: false),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creation_user_id = table.Column<int>(type: "integer", nullable: true),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_update_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_patient_charges", x => x.id);
                    table.ForeignKey(
                        name: "fk_patient_charges_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_patient_charges_patients_fk_patient_id",
                        column: x => x.fk_patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "charge_payments",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_charge_id = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    payment_date = table.Column<DateOnly>(type: "date", nullable: false),
                    payment_method = table.Column<int>(type: "integer", nullable: false),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creation_user_id = table.Column<int>(type: "integer", nullable: true),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_update_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_charge_payments", x => x.id);
                    table.ForeignKey(
                        name: "fk_charge_payments_patient_charges_fk_charge_id",
                        column: x => x.fk_charge_id,
                        principalTable: "patient_charges",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_charge_payments_fk_charge_id",
                table: "charge_payments",
                column: "fk_charge_id");

            migrationBuilder.CreateIndex(
                name: "ix_charge_payments_payment_date",
                table: "charge_payments",
                column: "payment_date");

            migrationBuilder.CreateIndex(
                name: "ix_patient_charges_fk_doctor_id_charge_date",
                table: "patient_charges",
                columns: new[] { "fk_doctor_id", "charge_date" });

            migrationBuilder.CreateIndex(
                name: "ix_patient_charges_fk_patient_id",
                table: "patient_charges",
                column: "fk_patient_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "charge_payments");

            migrationBuilder.DropTable(
                name: "patient_charges");

            migrationBuilder.DropColumn(
                name: "fee_paid_on",
                table: "appointments");
        }
    }
}
