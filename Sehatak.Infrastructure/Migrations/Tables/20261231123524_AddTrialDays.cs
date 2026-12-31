using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class AddTrialDays : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "trial_days",
                schema: "lookup",
                table: "subscription_plans",
                type: "integer",
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "lookup",
                table: "subscription_plans",
                keyColumn: "id",
                keyValue: 0,
                column: "trial_days",
                value: 30);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "trial_days",
                schema: "lookup",
                table: "subscription_plans");
        }
    }
}
