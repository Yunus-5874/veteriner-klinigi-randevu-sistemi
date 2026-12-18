using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetClinicSystem.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPetWeight : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "WeightKg",
                table: "Pets",
                type: "decimal(7,2)",
                precision: 7,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WeightKg",
                table: "Pets");
        }
    }
}
