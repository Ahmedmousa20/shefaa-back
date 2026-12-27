using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class AddWhatsAppDelivery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "appointment_at",
                table: "whatsapp_messages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "error",
                table: "whatsapp_messages",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "fk_appointment_id",
                table: "whatsapp_messages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "provider_message_id",
                table: "whatsapp_messages",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "whatsapp_opt_in",
                table: "patients",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "ix_whatsapp_messages_fk_appointment_id_message_type_appointmen~",
                table: "whatsapp_messages",
                columns: new[] { "fk_appointment_id", "message_type", "appointment_at" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_whatsapp_messages_appointments_fk_appointment_id",
                table: "whatsapp_messages",
                column: "fk_appointment_id",
                principalTable: "appointments",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_whatsapp_messages_appointments_fk_appointment_id",
                table: "whatsapp_messages");

            migrationBuilder.DropIndex(
                name: "ix_whatsapp_messages_fk_appointment_id_message_type_appointmen~",
                table: "whatsapp_messages");

            migrationBuilder.DropColumn(
                name: "appointment_at",
                table: "whatsapp_messages");

            migrationBuilder.DropColumn(
                name: "error",
                table: "whatsapp_messages");

            migrationBuilder.DropColumn(
                name: "fk_appointment_id",
                table: "whatsapp_messages");

            migrationBuilder.DropColumn(
                name: "provider_message_id",
                table: "whatsapp_messages");

            migrationBuilder.DropColumn(
                name: "whatsapp_opt_in",
                table: "patients");
        }
    }
}
