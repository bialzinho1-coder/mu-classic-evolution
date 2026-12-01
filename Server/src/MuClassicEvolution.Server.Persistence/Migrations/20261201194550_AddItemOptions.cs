using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MuClassicEvolution.Server.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddItemOptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Durability",
                table: "VaultItems",
                type: "integer",
                nullable: false,
                defaultValue: 255); // decisão #90: o que já está no baú fica cheio

            migrationBuilder.AddColumn<int>(
                name: "Options",
                table: "VaultItems",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Options",
                table: "Items",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Durability",
                table: "VaultItems");

            migrationBuilder.DropColumn(
                name: "Options",
                table: "VaultItems");

            migrationBuilder.DropColumn(
                name: "Options",
                table: "Items");
        }
    }
}
