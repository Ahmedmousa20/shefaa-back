using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class AddBookingRulesPlansAndRefreshTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "requested_billing_cycle",
                table: "subscriptions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "requested_plan",
                table: "subscriptions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "duration_minutes",
                table: "appointments",
                type: "integer",
                nullable: false,
                defaultValue: 20);

            migrationBuilder.AddColumn<bool>(
                name: "reserves_slot",
                table: "appointments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    fk_assistant_id = table.Column<int>(type: "integer", nullable: true),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    revoked_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refresh_tokens", x => x.id);
                    table.ForeignKey(
                        name: "fk_refresh_tokens_assistants_fk_assistant_id",
                        column: x => x.fk_assistant_id,
                        principalTable: "assistants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_refresh_tokens_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "subscription_plans",
                schema: "lookup",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name_ar = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    price_monthly = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    price_annual = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    branches_limit = table.Column<int>(type: "integer", nullable: true),
                    assistants_limit = table.Column<int>(type: "integer", nullable: true),
                    patients_limit = table.Column<int>(type: "integer", nullable: true),
                    whatsapp_messages_limit = table.Column<int>(type: "integer", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subscription_plans", x => x.id);
                });

            migrationBuilder.InsertData(
                schema: "lookup",
                table: "subscription_plans",
                columns: new[] { "id", "assistants_limit", "branches_limit", "is_active", "name", "name_ar", "patients_limit", "price_annual", "price_monthly", "sort_order", "whatsapp_messages_limit" },
                values: new object[,]
                {
                    { 0, 0, 1, true, "Trial", "تجربة مجانية", 30, null, 0m, 0, 50 },
                    { 1, 1, 1, true, "Starter", "ستارتر", null, null, 499m, 1, 300 },
                    { 2, 3, 3, true, "Pro", "برو", null, null, 999m, 2, 1500 },
                    { 3, 15, 10, true, "Clinic", "كلينيك", null, null, 2499m, 3, 6000 }
                });

            // Bookings made before this rule: give each its branch's duration, and let only the first one
            // of a double-booked time hold it. No appointment is changed otherwise or removed.
            migrationBuilder.Sql("""
                UPDATE appointments a
                SET duration_minutes = CASE a.visit_type WHEN 1 THEN b.followup_duration ELSE b.consultation_duration END
                FROM branches b
                WHERE b.id = a.fk_branch_id;

                UPDATE appointments a
                SET reserves_slot = NOT EXISTS (
                    SELECT 1 FROM appointments earlier
                    WHERE earlier.fk_branch_id = a.fk_branch_id
                      AND earlier.appointment_date = a.appointment_date
                      AND earlier.time_slot = a.time_slot
                      AND earlier.status NOT IN (5, 6)
                      AND earlier.id < a.id);
                """);

            migrationBuilder.CreateIndex(
                name: "ux_appointments_reserved_slot",
                table: "appointments",
                columns: new[] { "fk_branch_id", "appointment_date", "time_slot" },
                unique: true,
                filter: "reserves_slot AND status NOT IN (5, 6)");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_fk_assistant_id",
                table: "refresh_tokens",
                column: "fk_assistant_id");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_fk_doctor_id",
                table: "refresh_tokens",
                column: "fk_doctor_id");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_token_hash",
                table: "refresh_tokens",
                column: "token_hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "refresh_tokens");

            migrationBuilder.DropTable(
                name: "subscription_plans",
                schema: "lookup");

            migrationBuilder.DropIndex(
                name: "ux_appointments_reserved_slot",
                table: "appointments");

            migrationBuilder.DropColumn(
                name: "requested_billing_cycle",
                table: "subscriptions");

            migrationBuilder.DropColumn(
                name: "requested_plan",
                table: "subscriptions");

            migrationBuilder.DropColumn(
                name: "duration_minutes",
                table: "appointments");

            migrationBuilder.DropColumn(
                name: "reserves_slot",
                table: "appointments");
        }
    }
}
