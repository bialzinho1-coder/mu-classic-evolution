using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MuClassicEvolution.Server.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPetData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "PetExperience",
                table: "Items",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<int>(
                name: "PetLevel",
                table: "Items",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PetLife",
                table: "Items",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PetExperience",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "PetLevel",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "PetLife",
                table: "Items");
        }
    }
}
