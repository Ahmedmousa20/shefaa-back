using System.Linq;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class UseXminAndSeedLookups : Migration
    {
        private static readonly string[] VersionedTables =
        [
            "appointments", "assistants", "branches", "doctors",
            "patients", "prescriptions", "subscriptions", "visits"
        ];

        private static readonly (string Name, string NameAr)[] Specialties =
        [
            ("Dentistry", "طب الأسنان"),
            ("General practice", "طب عام"),
            ("Internal medicine", "باطنة"),
            ("Orthopedics", "عظام"),
            ("Dermatology", "جلدية"),
            ("Ophthalmology", "عيون"),
            ("Pediatrics", "أطفال"),
            ("Obstetrics and gynecology", "نساء وتوليد"),
            ("Ear, nose, and throat", "أنف وأذن وحنجرة"),
        ];

        private static readonly (string Name, string NameAr)[] Cities =
        [
            ("Cairo", "القاهرة"),
            ("Giza", "الجيزة"),
            ("Alexandria", "الإسكندرية"),
            ("Qalyubia", "القليوبية"),
            ("Dakahlia", "الدقهلية"),
            ("Sharqia", "الشرقية"),
            ("Gharbia", "الغربية"),
            ("Monufia", "المنوفية"),
            ("Beheira", "البحيرة"),
            ("Kafr El Sheikh", "كفر الشيخ"),
            ("Damietta", "دمياط"),
            ("Port Said", "بورسعيد"),
            ("Ismailia", "الإسماعيلية"),
            ("Suez", "السويس"),
            ("Faiyum", "الفيوم"),
            ("Beni Suef", "بني سويف"),
            ("Minya", "المنيا"),
            ("Asyut", "أسيوط"),
            ("Sohag", "سوهاج"),
            ("Qena", "قنا"),
            ("Luxor", "الأقصر"),
            ("Aswan", "أسوان"),
            ("Red Sea", "البحر الأحمر"),
            ("New Valley", "الوادي الجديد"),
            ("Matrouh", "مطروح"),
            ("North Sinai", "شمال سيناء"),
            ("South Sinai", "جنوب سيناء"),
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Nothing ever filled this column, so every insert failed. The model now uses
            // PostgreSQL's built-in xmin system column, which needs no column of its own.
            foreach (var table in VersionedTables)
                migrationBuilder.DropColumn(name: "concurrency_version", table: table);

            SeedIfEmpty(migrationBuilder, "lookup.specialties", Specialties);
            SeedIfEmpty(migrationBuilder, "lookup.cities", Cities);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Seeded lookup rows stay, because doctors and branches may reference them
            foreach (var table in VersionedTables)
                migrationBuilder.AddColumn<byte[]>(
                    name: "concurrency_version",
                    table: table,
                    type: "bytea",
                    rowVersion: true,
                    nullable: false,
                    defaultValue: new byte[0]);
        }

        private static void SeedIfEmpty(
            MigrationBuilder migrationBuilder, string table, (string Name, string NameAr)[] rows)
        {
            var values = string.Join(", ", rows.Select((r, i) => $"({i}, '{r.Name}', '{r.NameAr}')"));

            migrationBuilder.Sql($"""
                INSERT INTO {table} (name, name_ar, is_active, creation_date)
                SELECT v.name, v.name_ar, TRUE, now()
                FROM (VALUES {values}) AS v(position, name, name_ar)
                WHERE NOT EXISTS (SELECT 1 FROM {table})
                ORDER BY v.position;
                """);
        }
    }
}
