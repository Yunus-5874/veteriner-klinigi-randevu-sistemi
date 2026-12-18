using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetClinicSystem.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddVeterinarianServiceAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VeterinarianServiceAssignments",
                columns: table => new
                {
                    VeterinarianProfileId = table.Column<int>(type: "int", nullable: false),
                    VeterinaryServiceId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinarianServiceAssignments", x => new { x.VeterinarianProfileId, x.VeterinaryServiceId });
                    table.ForeignKey(
                        name: "FK_VeterinarianServiceAssignments_VeterinarianProfiles_VeterinarianProfileId",
                        column: x => x.VeterinarianProfileId,
                        principalTable: "VeterinarianProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VeterinarianServiceAssignments_VeterinaryServices_VeterinaryServiceId",
                        column: x => x.VeterinaryServiceId,
                        principalTable: "VeterinaryServices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VeterinarianServiceAssignments_VeterinaryServiceId",
                table: "VeterinarianServiceAssignments",
                column: "VeterinaryServiceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VeterinarianServiceAssignments");
        }
    }
}
