using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class AddPlanManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "price_monthly",
                schema: "lookup",
                table: "subscription_plans",
                newName: "price");

            migrationBuilder.AddColumn<int>(
                name: "automations_limit",
                schema: "lookup",
                table: "subscription_plans",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "duration_unit",
                schema: "lookup",
                table: "subscription_plans",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "duration_value",
                schema: "lookup",
                table: "subscription_plans",
                type: "integer",
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "lookup",
                table: "subscription_plans",
                keyColumn: "id",
                keyValue: 0,
                columns: new[] { "automations_limit", "duration_unit", "duration_value" },
                values: new object[] { 20, null, null });

            migrationBuilder.UpdateData(
                schema: "lookup",
                table: "subscription_plans",
                keyColumn: "id",
                keyValue: 1,
                columns: new[] { "automations_limit", "duration_unit", "duration_value", "name_ar" },
                values: new object[] { 20, 1, 1, "Starter" });

            migrationBuilder.UpdateData(
                schema: "lookup",
                table: "subscription_plans",
                keyColumn: "id",
                keyValue: 2,
                columns: new[] { "automations_limit", "duration_unit", "duration_value", "name_ar" },
                values: new object[] { 20, 1, 1, "Pro" });

            migrationBuilder.UpdateData(
                schema: "lookup",
                table: "subscription_plans",
                keyColumn: "id",
                keyValue: 3,
                columns: new[] { "automations_limit", "duration_unit", "duration_value", "name_ar" },
                values: new object[] { 20, 1, 1, "Clinic" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "automations_limit",
                schema: "lookup",
                table: "subscription_plans");

            migrationBuilder.DropColumn(
                name: "duration_unit",
                schema: "lookup",
                table: "subscription_plans");

            migrationBuilder.DropColumn(
                name: "duration_value",
                schema: "lookup",
                table: "subscription_plans");

            migrationBuilder.RenameColumn(
                name: "price",
                schema: "lookup",
                table: "subscription_plans",
                newName: "price_monthly");

            migrationBuilder.UpdateData(
                schema: "lookup",
                table: "subscription_plans",
                keyColumn: "id",
                keyValue: 1,
                column: "name_ar",
                value: "ستارتر");

            migrationBuilder.UpdateData(
                schema: "lookup",
                table: "subscription_plans",
                keyColumn: "id",
                keyValue: 2,
                column: "name_ar",
                value: "برو");

            migrationBuilder.UpdateData(
                schema: "lookup",
                table: "subscription_plans",
                keyColumn: "id",
                keyValue: 3,
                column: "name_ar",
                value: "كلينيك");
        }
    }
}
