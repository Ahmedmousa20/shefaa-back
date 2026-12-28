using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class AddAutomationRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_whatsapp_messages_fk_appointment_id_message_type_appointmen~",
                table: "whatsapp_messages");

            migrationBuilder.AddColumn<int>(
                name: "fk_automation_rule_id",
                table: "whatsapp_messages",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "whatsapp_templates",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    body = table.Column<string>(type: "text", nullable: false),
                    examples = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    rejection_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    last_checked_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_whatsapp_templates", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "automation_rules",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    trigger = table.Column<int>(type: "integer", nullable: false),
                    offset_value = table.Column<int>(type: "integer", nullable: true),
                    offset_unit = table.Column<int>(type: "integer", nullable: true),
                    active_since = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    body = table.Column<string>(type: "text", nullable: false),
                    fk_template_id = table.Column<int>(type: "integer", nullable: false),
                    live_body = table.Column<string>(type: "text", nullable: true),
                    fk_live_template_id = table.Column<int>(type: "integer", nullable: true),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creation_user_id = table.Column<int>(type: "integer", nullable: true),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_update_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_automation_rules", x => x.id);
                    table.ForeignKey(
                        name: "fk_automation_rules_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_automation_rules_whatsapp_templates_fk_live_template_id",
                        column: x => x.fk_live_template_id,
                        principalTable: "whatsapp_templates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_automation_rules_whatsapp_templates_fk_template_id",
                        column: x => x.fk_template_id,
                        principalTable: "whatsapp_templates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_whatsapp_messages_fk_appointment_id_fk_automation_rule_id_a~",
                table: "whatsapp_messages",
                columns: new[] { "fk_appointment_id", "fk_automation_rule_id", "appointment_at" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_whatsapp_messages_fk_automation_rule_id",
                table: "whatsapp_messages",
                column: "fk_automation_rule_id");

            migrationBuilder.CreateIndex(
                name: "ix_automation_rules_fk_doctor_id",
                table: "automation_rules",
                column: "fk_doctor_id");

            migrationBuilder.CreateIndex(
                name: "ix_automation_rules_fk_live_template_id",
                table: "automation_rules",
                column: "fk_live_template_id");

            migrationBuilder.CreateIndex(
                name: "ix_automation_rules_fk_template_id",
                table: "automation_rules",
                column: "fk_template_id");

            migrationBuilder.CreateIndex(
                name: "ix_whatsapp_templates_name",
                table: "whatsapp_templates",
                column: "name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_whatsapp_messages_automation_rules_fk_automation_rule_id",
                table: "whatsapp_messages",
                column: "fk_automation_rule_id",
                principalTable: "automation_rules",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_whatsapp_messages_automation_rules_fk_automation_rule_id",
                table: "whatsapp_messages");

            migrationBuilder.DropTable(
                name: "automation_rules");

            migrationBuilder.DropTable(
                name: "whatsapp_templates");

            migrationBuilder.DropIndex(
                name: "ix_whatsapp_messages_fk_appointment_id_fk_automation_rule_id_a~",
                table: "whatsapp_messages");

            migrationBuilder.DropIndex(
                name: "ix_whatsapp_messages_fk_automation_rule_id",
                table: "whatsapp_messages");

            migrationBuilder.DropColumn(
                name: "fk_automation_rule_id",
                table: "whatsapp_messages");

            migrationBuilder.CreateIndex(
                name: "ix_whatsapp_messages_fk_appointment_id_message_type_appointmen~",
                table: "whatsapp_messages",
                columns: new[] { "fk_appointment_id", "message_type", "appointment_at" },
                unique: true);
        }
    }
}
