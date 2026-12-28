using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class LinkWhatsAppPerClinic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_automation_rules_whatsapp_templates_fk_live_template_id",
                table: "automation_rules");

            migrationBuilder.DropForeignKey(
                name: "fk_automation_rules_whatsapp_templates_fk_template_id",
                table: "automation_rules");

            migrationBuilder.DropIndex(
                name: "ix_whatsapp_templates_name",
                table: "whatsapp_templates");

            migrationBuilder.AddColumn<int>(
                name: "fk_doctor_id",
                table: "whatsapp_templates",
                type: "integer",
                nullable: true);

            // Clinics shared the texts. Each one gets its own copy, which its own account has to approve.
            migrationBuilder.Sql("""
                INSERT INTO whatsapp_templates (fk_doctor_id, name, body, examples, status, creation_date)
                SELECT DISTINCT r.fk_doctor_id, t.name, t.body, t.examples, 0, now()
                FROM automation_rules r JOIN whatsapp_templates t ON t.id = r.fk_template_id;

                UPDATE automation_rules r
                SET fk_template_id = own.id, fk_live_template_id = NULL, live_body = NULL
                FROM whatsapp_templates shared JOIN whatsapp_templates own ON own.name = shared.name
                WHERE shared.id = r.fk_template_id AND own.fk_doctor_id = r.fk_doctor_id;

                DELETE FROM whatsapp_templates WHERE fk_doctor_id IS NULL;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "fk_doctor_id",
                table: "whatsapp_templates",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "cleared_at",
                table: "whatsapp_messages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "whatsapp_accounts",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    business_account_id = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    phone_number_id = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    display_number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    verified_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    access_token = table.Column<string>(type: "text", nullable: false),
                    token_expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    problem = table.Column<int>(type: "integer", nullable: true),
                    connected_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creation_user_id = table.Column<int>(type: "integer", nullable: true),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_update_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_whatsapp_accounts", x => x.id);
                    table.ForeignKey(
                        name: "fk_whatsapp_accounts_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_whatsapp_templates_fk_doctor_id_name",
                table: "whatsapp_templates",
                columns: new[] { "fk_doctor_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_whatsapp_messages_provider_message_id",
                table: "whatsapp_messages",
                column: "provider_message_id");

            migrationBuilder.CreateIndex(
                name: "ix_whatsapp_accounts_fk_doctor_id",
                table: "whatsapp_accounts",
                column: "fk_doctor_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_whatsapp_accounts_phone_number_id",
                table: "whatsapp_accounts",
                column: "phone_number_id",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_automation_rules_whatsapp_templates_fk_live_template_id",
                table: "automation_rules",
                column: "fk_live_template_id",
                principalTable: "whatsapp_templates",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_automation_rules_whatsapp_templates_fk_template_id",
                table: "automation_rules",
                column: "fk_template_id",
                principalTable: "whatsapp_templates",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_whatsapp_templates_doctors_fk_doctor_id",
                table: "whatsapp_templates",
                column: "fk_doctor_id",
                principalTable: "doctors",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_automation_rules_whatsapp_templates_fk_live_template_id",
                table: "automation_rules");

            migrationBuilder.DropForeignKey(
                name: "fk_automation_rules_whatsapp_templates_fk_template_id",
                table: "automation_rules");

            migrationBuilder.DropForeignKey(
                name: "fk_whatsapp_templates_doctors_fk_doctor_id",
                table: "whatsapp_templates");

            migrationBuilder.DropTable(
                name: "whatsapp_accounts");

            migrationBuilder.DropIndex(
                name: "ix_whatsapp_templates_fk_doctor_id_name",
                table: "whatsapp_templates");

            migrationBuilder.DropIndex(
                name: "ix_whatsapp_messages_provider_message_id",
                table: "whatsapp_messages");

            migrationBuilder.Sql("""
                UPDATE automation_rules r
                SET fk_template_id = (SELECT min(s.id) FROM whatsapp_templates s WHERE s.name = t.name),
                    fk_live_template_id = NULL, live_body = NULL
                FROM whatsapp_templates t WHERE t.id = r.fk_template_id;

                DELETE FROM whatsapp_templates t WHERE EXISTS (SELECT 1 FROM whatsapp_templates s WHERE s.name = t.name AND s.id < t.id);
                """);

            migrationBuilder.DropColumn(
                name: "fk_doctor_id",
                table: "whatsapp_templates");

            migrationBuilder.DropColumn(
                name: "cleared_at",
                table: "whatsapp_messages");

            migrationBuilder.CreateIndex(
                name: "ix_whatsapp_templates_name",
                table: "whatsapp_templates",
                column: "name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_automation_rules_whatsapp_templates_fk_live_template_id",
                table: "automation_rules",
                column: "fk_live_template_id",
                principalTable: "whatsapp_templates",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_automation_rules_whatsapp_templates_fk_template_id",
                table: "automation_rules",
                column: "fk_template_id",
                principalTable: "whatsapp_templates",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
