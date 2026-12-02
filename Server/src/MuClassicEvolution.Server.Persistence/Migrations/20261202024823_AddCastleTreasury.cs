using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MuClassicEvolution.Server.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCastleTreasury : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ChaosTaxPercent",
                table: "Castles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastLordMixAt",
                table: "Castles",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StoreTaxPercent",
                table: "Castles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "Treasury",
                table: "Castles",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ChaosTaxPercent",
                table: "Castles");

            migrationBuilder.DropColumn(
                name: "LastLordMixAt",
                table: "Castles");

            migrationBuilder.DropColumn(
                name: "StoreTaxPercent",
                table: "Castles");

            migrationBuilder.DropColumn(
                name: "Treasury",
                table: "Castles");
        }
    }
}
