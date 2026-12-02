using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MuClassicEvolution.Server.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSiegeRegistrations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SiegeRegistrations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GuildId = table.Column<Guid>(type: "uuid", nullable: false),
                    CycleStart = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Marks = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SiegeRegistrations", x => x.Id);
                });

            // Decisão #103: o cerco antigo (abstrato) saiu; o castelo passa a ser o do Vale de Loren, sem dono até o primeiro cerco de verdade.
            migrationBuilder.Sql("UPDATE \"Castles\" SET \"Name\" = 'Castelo de Loren', \"OwnerAllianceId\" = NULL;");

            migrationBuilder.CreateIndex(
                name: "IX_SiegeRegistrations_CycleStart_GuildId",
                table: "SiegeRegistrations",
                columns: new[] { "CycleStart", "GuildId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SiegeRegistrations");
        }
    }
}
