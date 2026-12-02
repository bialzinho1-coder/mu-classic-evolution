using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MuClassicEvolution.Server.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRenasRegistered : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RenasRegistered",
                table: "Characters",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RenasRegistered",
                table: "Characters");
        }
    }
}
