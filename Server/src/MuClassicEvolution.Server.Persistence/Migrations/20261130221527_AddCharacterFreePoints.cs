using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MuClassicEvolution.Server.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCharacterFreePoints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FreePoints",
                table: "Characters",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Personagens criados antes desta migração já subiram de nível sem ganhar pontos —
            // credita o que deveriam ter recebido (7/nível para Magic Gladiator=4 e Dark Lord=5,
            // 5/nível para as demais classes; ver ClassBaseStatsTable).
            migrationBuilder.Sql(
                """
                UPDATE "Characters"
                SET "FreePoints" = ("Level" - 1) * CASE WHEN "Class" IN (4, 5) THEN 7 ELSE 5 END
                WHERE "Level" > 1;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FreePoints",
                table: "Characters");
        }
    }
}
