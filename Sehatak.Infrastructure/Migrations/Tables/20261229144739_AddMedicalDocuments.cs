using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class AddMedicalDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "visit_attachments");

            migrationBuilder.CreateTable(
                name: "medical_documents",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    fk_patient_id = table.Column<int>(type: "integer", nullable: false),
                    fk_appointment_id = table.Column<int>(type: "integer", nullable: true),
                    fk_assistant_id = table.Column<int>(type: "integer", nullable: true),
                    document_type = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    document_date = table.Column<DateOnly>(type: "date", nullable: false),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    files = table.Column<List<string>>(type: "text[]", nullable: false),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creation_user_id = table.Column<int>(type: "integer", nullable: true),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_update_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_medical_documents", x => x.id);
                    table.ForeignKey(
                        name: "fk_medical_documents_appointments_fk_appointment_id",
                        column: x => x.fk_appointment_id,
                        principalTable: "appointments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_medical_documents_assistants_fk_assistant_id",
                        column: x => x.fk_assistant_id,
                        principalTable: "assistants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_medical_documents_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_medical_documents_patients_fk_patient_id",
                        column: x => x.fk_patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_medical_documents_fk_appointment_id",
                table: "medical_documents",
                column: "fk_appointment_id");

            migrationBuilder.CreateIndex(
                name: "ix_medical_documents_fk_assistant_id",
                table: "medical_documents",
                column: "fk_assistant_id");

            migrationBuilder.CreateIndex(
                name: "ix_medical_documents_fk_doctor_id",
                table: "medical_documents",
                column: "fk_doctor_id");

            migrationBuilder.CreateIndex(
                name: "ix_medical_documents_fk_patient_id",
                table: "medical_documents",
                column: "fk_patient_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "medical_documents");

            migrationBuilder.CreateTable(
                name: "visit_attachments",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_visit_id = table.Column<int>(type: "integer", nullable: false),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    file_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    file_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    file_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_visit_attachments", x => x.id);
                    table.ForeignKey(
                        name: "fk_visit_attachments_visits_fk_visit_id",
                        column: x => x.fk_visit_id,
                        principalTable: "visits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_visit_attachments_fk_visit_id",
                table: "visit_attachments",
                column: "fk_visit_id");
        }
    }
}
