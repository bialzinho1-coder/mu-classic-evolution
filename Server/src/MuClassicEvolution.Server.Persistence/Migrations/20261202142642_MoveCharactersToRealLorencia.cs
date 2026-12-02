using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MuClassicEvolution.Server.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveCharactersToRealLorencia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Decisão #118: Lorencia passou pro tamanho do original (2048 unidades) — quem estava lá vai pra cidade nova.
            migrationBuilder.Sql($"UPDATE \"Characters\" SET \"PositionX\" = {MapCatalog.LorenciaSpawn.X}, \"PositionY\" = {MapCatalog.LorenciaSpawn.Y} WHERE \"MapId\" = 1;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE \"Characters\" SET \"PositionX\" = 500, \"PositionY\" = 575 WHERE \"MapId\" = 1;");
        }
    }
}
