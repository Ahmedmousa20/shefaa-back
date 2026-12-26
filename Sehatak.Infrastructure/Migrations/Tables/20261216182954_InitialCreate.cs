using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Sehatak.Infrastructure.Migrations.Tables
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "lookup");

            migrationBuilder.CreateTable(
                name: "cities",
                schema: "lookup",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    name_ar = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cities", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "specialties",
                schema: "lookup",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    name_ar = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_specialties", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "doctors",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    display_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    fk_specialty_id = table.Column<int>(type: "integer", nullable: false),
                    academic_title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    bio = table.Column<string>(type: "text", nullable: true),
                    photo_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    years_of_experience = table.Column<int>(type: "integer", nullable: false),
                    phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    whatsapp = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    password_hash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    facebook_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    instagram_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    page_template = table.Column<int>(type: "integer", nullable: false),
                    whatsapp_opt_in = table.Column<bool>(type: "boolean", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    trial_end_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creation_user_id = table.Column<int>(type: "integer", nullable: true),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_update_user_id = table.Column<int>(type: "integer", nullable: true),
                    concurrency_version = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_doctors", x => x.id);
                    table.ForeignKey(
                        name: "fk_doctors_specialties_fk_specialty_id",
                        column: x => x.fk_specialty_id,
                        principalSchema: "lookup",
                        principalTable: "specialties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assistants",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    password_hash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creation_user_id = table.Column<int>(type: "integer", nullable: true),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_update_user_id = table.Column<int>(type: "integer", nullable: true),
                    concurrency_version = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assistants", x => x.id);
                    table.ForeignKey(
                        name: "fk_assistants_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "branches",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    name_ar = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    fk_city_id = table.Column<int>(type: "integer", nullable: true),
                    address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    consultation_fee = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    followup_fee = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    consultation_duration = table.Column<int>(type: "integer", nullable: false),
                    followup_duration = table.Column<int>(type: "integer", nullable: false),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creation_user_id = table.Column<int>(type: "integer", nullable: true),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_update_user_id = table.Column<int>(type: "integer", nullable: true),
                    concurrency_version = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branches", x => x.id);
                    table.ForeignKey(
                        name: "fk_branches_cities_fk_city_id",
                        column: x => x.fk_city_id,
                        principalSchema: "lookup",
                        principalTable: "cities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_branches_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "doctor_qualifications",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_doctor_qualifications", x => x.id);
                    table.ForeignKey(
                        name: "fk_doctor_qualifications_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "doctor_services",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    name_ar = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_doctor_services", x => x.id);
                    table.ForeignKey(
                        name: "fk_doctor_services_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "doctor_settings",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    setting_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    setting_value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_doctor_settings", x => x.id);
                    table.ForeignKey(
                        name: "fk_doctor_settings_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "page_sections",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    section_key = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_page_sections", x => x.id);
                    table.ForeignKey(
                        name: "fk_page_sections_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "page_texts",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    language = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false, defaultValue: "ar"),
                    bio = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    patient_message = table.Column<string>(type: "text", nullable: true),
                    patient_promise = table.Column<string>(type: "text", nullable: true),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_page_texts", x => x.id);
                    table.ForeignKey(
                        name: "fk_page_texts_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "patients",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    mobile = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    gender = table.Column<int>(type: "integer", nullable: true),
                    patient_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creation_user_id = table.Column<int>(type: "integer", nullable: true),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_update_user_id = table.Column<int>(type: "integer", nullable: true),
                    concurrency_version = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_patients", x => x.id);
                    table.ForeignKey(
                        name: "fk_patients_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "portfolio_items",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    item_type = table.Column<int>(type: "integer", nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    is_published = table.Column<bool>(type: "boolean", nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_portfolio_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_portfolio_items_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "referrals",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_referrer_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    colleague_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    colleague_mobile = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    colleague_specialty = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    note = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_referrals", x => x.id);
                    table.ForeignKey(
                        name: "fk_referrals_doctors_fk_referrer_doctor_id",
                        column: x => x.fk_referrer_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "subscriptions",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    plan = table.Column<int>(type: "integer", nullable: false),
                    billing_cycle = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    receipt_image_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    payment_method = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    activated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creation_user_id = table.Column<int>(type: "integer", nullable: true),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_update_user_id = table.Column<int>(type: "integer", nullable: true),
                    concurrency_version = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subscriptions", x => x.id);
                    table.ForeignKey(
                        name: "fk_subscriptions_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "working_days",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_branch_id = table.Column<int>(type: "integer", nullable: false),
                    day_of_week = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    from_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    to_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_working_days", x => x.id);
                    table.ForeignKey(
                        name: "fk_working_days_branches_fk_branch_id",
                        column: x => x.fk_branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "appointments",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_patient_id = table.Column<int>(type: "integer", nullable: false),
                    fk_branch_id = table.Column<int>(type: "integer", nullable: false),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    appointment_date = table.Column<DateOnly>(type: "date", nullable: false),
                    time_slot = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    visit_type = table.Column<int>(type: "integer", nullable: false),
                    booking_source = table.Column<int>(type: "integer", nullable: false),
                    payment_method = table.Column<int>(type: "integer", nullable: false),
                    payment_status = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    is_urgent = table.Column<bool>(type: "boolean", nullable: false),
                    queue_number = table.Column<int>(type: "integer", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    fee_amount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creation_user_id = table.Column<int>(type: "integer", nullable: true),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_update_user_id = table.Column<int>(type: "integer", nullable: true),
                    concurrency_version = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_appointments", x => x.id);
                    table.ForeignKey(
                        name: "fk_appointments_branches_fk_branch_id",
                        column: x => x.fk_branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_appointments_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_appointments_patients_fk_patient_id",
                        column: x => x.fk_patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "patient_chronic_diseases",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_patient_id = table.Column<int>(type: "integer", nullable: false),
                    disease_name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_patient_chronic_diseases", x => x.id);
                    table.ForeignKey(
                        name: "fk_patient_chronic_diseases_patients_fk_patient_id",
                        column: x => x.fk_patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "whatsapp_messages",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    fk_patient_id = table.Column<int>(type: "integer", nullable: true),
                    message_type = table.Column<int>(type: "integer", nullable: false),
                    content = table.Column<string>(type: "text", nullable: true),
                    sent_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_whatsapp_messages", x => x.id);
                    table.ForeignKey(
                        name: "fk_whatsapp_messages_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_whatsapp_messages_patients_fk_patient_id",
                        column: x => x.fk_patient_id,
                        principalTable: "patients",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "visits",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_appointment_id = table.Column<int>(type: "integer", nullable: true),
                    fk_patient_id = table.Column<int>(type: "integer", nullable: false),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    visit_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creation_user_id = table.Column<int>(type: "integer", nullable: true),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_update_user_id = table.Column<int>(type: "integer", nullable: true),
                    concurrency_version = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_visits", x => x.id);
                    table.ForeignKey(
                        name: "fk_visits_appointments_fk_appointment_id",
                        column: x => x.fk_appointment_id,
                        principalTable: "appointments",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_visits_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_visits_patients_fk_patient_id",
                        column: x => x.fk_patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "prescriptions",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_visit_id = table.Column<int>(type: "integer", nullable: false),
                    fk_patient_id = table.Column<int>(type: "integer", nullable: false),
                    fk_doctor_id = table.Column<int>(type: "integer", nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    branding_type = table.Column<int>(type: "integer", nullable: false),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creation_user_id = table.Column<int>(type: "integer", nullable: true),
                    last_update_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_update_user_id = table.Column<int>(type: "integer", nullable: true),
                    concurrency_version = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_prescriptions", x => x.id);
                    table.ForeignKey(
                        name: "fk_prescriptions_doctors_fk_doctor_id",
                        column: x => x.fk_doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_prescriptions_patients_fk_patient_id",
                        column: x => x.fk_patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_prescriptions_visits_fk_visit_id",
                        column: x => x.fk_visit_id,
                        principalTable: "visits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "visit_attachments",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fk_visit_id = table.Column<int>(type: "integer", nullable: false),
                    file_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    file_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    file_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    creation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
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
                name: "ix_appointments_fk_branch_id_appointment_date",
                table: "appointments",
                columns: new[] { "fk_branch_id", "appointment_date" });

            migrationBuilder.CreateIndex(
                name: "ix_appointments_fk_doctor_id_appointment_date",
                table: "appointments",
                columns: new[] { "fk_doctor_id", "appointment_date" });

            migrationBuilder.CreateIndex(
                name: "ix_appointments_fk_patient_id",
                table: "appointments",
                column: "fk_patient_id");

            migrationBuilder.CreateIndex(
                name: "ix_assistants_fk_doctor_id",
                table: "assistants",
                column: "fk_doctor_id");

            migrationBuilder.CreateIndex(
                name: "ix_branches_fk_city_id",
                table: "branches",
                column: "fk_city_id");

            migrationBuilder.CreateIndex(
                name: "ix_branches_fk_doctor_id",
                table: "branches",
                column: "fk_doctor_id");

            migrationBuilder.CreateIndex(
                name: "ix_doctor_qualifications_fk_doctor_id",
                table: "doctor_qualifications",
                column: "fk_doctor_id");

            migrationBuilder.CreateIndex(
                name: "ix_doctor_services_fk_doctor_id",
                table: "doctor_services",
                column: "fk_doctor_id");

            migrationBuilder.CreateIndex(
                name: "ix_doctor_settings_fk_doctor_id_setting_key",
                table: "doctor_settings",
                columns: new[] { "fk_doctor_id", "setting_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_doctors_email",
                table: "doctors",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_doctors_fk_specialty_id",
                table: "doctors",
                column: "fk_specialty_id");

            migrationBuilder.CreateIndex(
                name: "ix_doctors_slug",
                table: "doctors",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_page_sections_fk_doctor_id_section_key",
                table: "page_sections",
                columns: new[] { "fk_doctor_id", "section_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_page_texts_fk_doctor_id_language",
                table: "page_texts",
                columns: new[] { "fk_doctor_id", "language" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_patient_chronic_diseases_fk_patient_id",
                table: "patient_chronic_diseases",
                column: "fk_patient_id");

            migrationBuilder.CreateIndex(
                name: "ix_patients_fk_doctor_id_mobile",
                table: "patients",
                columns: new[] { "fk_doctor_id", "mobile" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_portfolio_items_fk_doctor_id",
                table: "portfolio_items",
                column: "fk_doctor_id");

            migrationBuilder.CreateIndex(
                name: "ix_prescriptions_fk_doctor_id",
                table: "prescriptions",
                column: "fk_doctor_id");

            migrationBuilder.CreateIndex(
                name: "ix_prescriptions_fk_patient_id",
                table: "prescriptions",
                column: "fk_patient_id");

            migrationBuilder.CreateIndex(
                name: "ix_prescriptions_fk_visit_id",
                table: "prescriptions",
                column: "fk_visit_id");

            migrationBuilder.CreateIndex(
                name: "ix_referrals_fk_referrer_doctor_id",
                table: "referrals",
                column: "fk_referrer_doctor_id");

            migrationBuilder.CreateIndex(
                name: "ix_subscriptions_fk_doctor_id",
                table: "subscriptions",
                column: "fk_doctor_id");

            migrationBuilder.CreateIndex(
                name: "ix_visit_attachments_fk_visit_id",
                table: "visit_attachments",
                column: "fk_visit_id");

            migrationBuilder.CreateIndex(
                name: "ix_visits_fk_appointment_id",
                table: "visits",
                column: "fk_appointment_id");

            migrationBuilder.CreateIndex(
                name: "ix_visits_fk_doctor_id",
                table: "visits",
                column: "fk_doctor_id");

            migrationBuilder.CreateIndex(
                name: "ix_visits_fk_patient_id",
                table: "visits",
                column: "fk_patient_id");

            migrationBuilder.CreateIndex(
                name: "ix_whatsapp_messages_fk_doctor_id",
                table: "whatsapp_messages",
                column: "fk_doctor_id");

            migrationBuilder.CreateIndex(
                name: "ix_whatsapp_messages_fk_patient_id",
                table: "whatsapp_messages",
                column: "fk_patient_id");

            migrationBuilder.CreateIndex(
                name: "ix_working_days_fk_branch_id_day_of_week",
                table: "working_days",
                columns: new[] { "fk_branch_id", "day_of_week" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assistants");

            migrationBuilder.DropTable(
                name: "doctor_qualifications");

            migrationBuilder.DropTable(
                name: "doctor_services");

            migrationBuilder.DropTable(
                name: "doctor_settings");

            migrationBuilder.DropTable(
                name: "page_sections");

            migrationBuilder.DropTable(
                name: "page_texts");

            migrationBuilder.DropTable(
                name: "patient_chronic_diseases");

            migrationBuilder.DropTable(
                name: "portfolio_items");

            migrationBuilder.DropTable(
                name: "prescriptions");

            migrationBuilder.DropTable(
                name: "referrals");

            migrationBuilder.DropTable(
                name: "subscriptions");

            migrationBuilder.DropTable(
                name: "visit_attachments");

            migrationBuilder.DropTable(
                name: "whatsapp_messages");

            migrationBuilder.DropTable(
                name: "working_days");

            migrationBuilder.DropTable(
                name: "visits");

            migrationBuilder.DropTable(
                name: "appointments");

            migrationBuilder.DropTable(
                name: "branches");

            migrationBuilder.DropTable(
                name: "patients");

            migrationBuilder.DropTable(
                name: "cities",
                schema: "lookup");

            migrationBuilder.DropTable(
                name: "doctors");

            migrationBuilder.DropTable(
                name: "specialties",
                schema: "lookup");
        }
    }
}
