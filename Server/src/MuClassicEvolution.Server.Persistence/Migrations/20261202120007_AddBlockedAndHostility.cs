using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MuClassicEvolution.Server.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBlockedAndHostility : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<List<string>>(
                name: "BlockedNames",
                table: "Characters",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'"); // personagens que já existem: lista vazia

            migrationBuilder.CreateTable(
                name: "Hostilities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SideA = table.Column<Guid>(type: "uuid", nullable: false),
                    SideB = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hostilities", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Hostilities");

            migrationBuilder.DropColumn(
                name: "BlockedNames",
                table: "Characters");
        }
    }
}
