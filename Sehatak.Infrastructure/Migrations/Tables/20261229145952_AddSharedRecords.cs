using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class AddSharedRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "shared_record_links",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    fk_patient_id = table.Column<int>(type: "integer", nullable: false),
                    other_patient_id = table.Column<int>(type: "integer", nullable: false),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_shared_record_links", x => x.id);
                    table.ForeignKey(
                        name: "fk_shared_record_links_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_shared_record_links_patients_fk_patient_id",
                        column: x => x.fk_patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "shared_record_views",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    patient_id = table.Column<int>(type: "integer", nullable: false),
                    other_patient_id = table.Column<int>(type: "integer", nullable: false),
                    viewed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_shared_record_views", x => x.id);
                    table.ForeignKey(
                        name: "fk_shared_record_views_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_patients_mobile",
                table: "patients",
                column: "mobile");

            migrationBuilder.CreateIndex(
                name: "ix_shared_record_links_fk_doctor_id",
                table: "shared_record_links",
                column: "fk_doctor_id");

            migrationBuilder.CreateIndex(
                name: "ix_shared_record_links_fk_patient_id_other_patient_id",
                table: "shared_record_links",
                columns: new[] { "fk_patient_id", "other_patient_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_shared_record_views_fk_doctor_id",
                table: "shared_record_views",
                column: "fk_doctor_id");

            migrationBuilder.CreateIndex(
                name: "ix_shared_record_views_other_patient_id",
                table: "shared_record_views",
                column: "other_patient_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "shared_record_links");

            migrationBuilder.DropTable(
                name: "shared_record_views");

            migrationBuilder.DropIndex(
                name: "ix_patients_mobile",
                table: "patients");
        }
    }
}
