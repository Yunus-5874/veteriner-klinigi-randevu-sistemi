using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetClinicSystem.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAppointmentExaminationNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExaminationNotes",
                table: "Appointments",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExaminedAtUtc",
                table: "Appointments",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExaminationNotes",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "ExaminedAtUtc",
                table: "Appointments");
        }
    }
}
