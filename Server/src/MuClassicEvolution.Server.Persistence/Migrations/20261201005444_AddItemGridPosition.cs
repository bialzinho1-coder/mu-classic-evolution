using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MuClassicEvolution.Server.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddItemGridPosition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GridX",
                table: "Items",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GridY",
                table: "Items",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GridX",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "GridY",
                table: "Items");
        }
    }
}
