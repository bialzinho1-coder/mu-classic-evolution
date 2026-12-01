using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MuClassicEvolution.Server.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGuildEmblem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Emblem",
                table: "Guilds",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Emblem",
                table: "Guilds");
        }
    }
}
