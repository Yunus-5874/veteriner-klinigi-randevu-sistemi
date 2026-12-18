using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetClinicSystem.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddVeterinarianWorkingHours : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "LicenseNumber",
                table: "VeterinarianProfiles",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.CreateTable(
                name: "VeterinarianWorkingHours",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DayOfWeek = table.Column<int>(type: "int", nullable: false),
                    OpensAt = table.Column<TimeOnly>(type: "time", nullable: false),
                    ClosesAt = table.Column<TimeOnly>(type: "time", nullable: false),
                    IsClosed = table.Column<bool>(type: "bit", nullable: false),
                    VeterinarianProfileId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinarianWorkingHours", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VeterinarianWorkingHours_VeterinarianProfiles_VeterinarianProfileId",
                        column: x => x.VeterinarianProfileId,
                        principalTable: "VeterinarianProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VeterinarianWorkingHours_VeterinarianProfileId_DayOfWeek",
                table: "VeterinarianWorkingHours",
                columns: new[] { "VeterinarianProfileId", "DayOfWeek" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VeterinarianWorkingHours");

            migrationBuilder.AlterColumn<string>(
                name: "LicenseNumber",
                table: "VeterinarianProfiles",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");
        }
    }
}
