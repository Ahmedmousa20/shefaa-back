using System.Linq;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using Sehatak.Infrastructure.Migrations.Seed;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class AddGovernoratesAndCities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "fk_governorate_id",
                schema: "lookup",
                table: "cities",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "governorates",
                schema: "lookup",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    name_ar = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_governorates", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_cities_fk_governorate_id",
                schema: "lookup",
                table: "cities",
                column: "fk_governorate_id");

            migrationBuilder.AddForeignKey(
                name: "fk_cities_governorates_fk_governorate_id",
                schema: "lookup",
                table: "cities",
                column: "fk_governorate_id",
                principalSchema: "lookup",
                principalTable: "governorates",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            SeedLocations(migrationBuilder);
        }

        private static void SeedLocations(MigrationBuilder migrationBuilder)
        {
            var governorates = string.Join(",\n", EgyptLocations.Governorates
                .Select((g, i) => $"({i}, '{g.Name}', '{g.NameAr}')"));

            migrationBuilder.Sql($"""
                INSERT INTO lookup.governorates (name, name_ar)
                SELECT v.name, v.name_ar
                FROM (VALUES {governorates}) AS v(position, name, name_ar)
                ORDER BY v.position;
                """);

            var cities = string.Join(",\n", EgyptLocations.Governorates
                .SelectMany(g => g.Cities.Select(c => $"('{g.Name}', '{c.Name}', '{c.NameAr}')")));

            migrationBuilder.Sql($"""
                CREATE TEMP TABLE seed_cities ON COMMIT DROP AS
                SELECT g.id AS governorate_id, v.name, v.name_ar
                FROM (VALUES {cities}) AS v(governorate, name, name_ar)
                JOIN lookup.governorates g ON g.name = v.governorate;

                -- Cities that are already there keep their id, because branches may point to them
                UPDATE lookup.cities c SET fk_governorate_id = s.governorate_id
                FROM seed_cities s
                WHERE c.fk_governorate_id IS NULL AND c.name_ar = s.name_ar;

                INSERT INTO lookup.cities (name, name_ar, fk_governorate_id, is_active, creation_date)
                SELECT s.name, s.name_ar, s.governorate_id, TRUE, now()
                FROM seed_cities s
                WHERE NOT EXISTS (
                    SELECT 1 FROM lookup.cities c
                    WHERE c.fk_governorate_id = s.governorate_id AND c.name_ar = s.name_ar);

                -- The previous migration listed the governorates themselves as cities
                DELETE FROM lookup.cities c
                USING lookup.governorates g
                WHERE c.fk_governorate_id IS NULL AND c.name_ar = g.name_ar
                    AND NOT EXISTS (SELECT 1 FROM branches b WHERE b.fk_city_id = c.id);

                UPDATE lookup.cities c SET fk_governorate_id = g.id
                FROM lookup.governorates g
                WHERE c.fk_governorate_id IS NULL AND c.name_ar = g.name_ar;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The seeded cities stay, because branches may refer to them
            migrationBuilder.DropForeignKey(
                name: "fk_cities_governorates_fk_governorate_id",
                schema: "lookup",
                table: "cities");

            migrationBuilder.DropTable(
                name: "governorates",
                schema: "lookup");

            migrationBuilder.DropIndex(
                name: "ix_cities_fk_governorate_id",
                schema: "lookup",
                table: "cities");

            migrationBuilder.DropColumn(
                name: "fk_governorate_id",
                schema: "lookup",
                table: "cities");
        }
    }
}
