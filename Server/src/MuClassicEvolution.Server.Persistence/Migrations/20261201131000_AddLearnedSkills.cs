using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MuClassicEvolution.Server.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLearnedSkills : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<List<int>>(
                name: "LearnedSkills",
                table: "Characters",
                type: "integer[]",
                nullable: false,
                defaultValueSql: "'{}'");

            // Decisão #79: o Dark Wizard nasce sabendo a Bola de Energia — os magos que já existem também.
            migrationBuilder.Sql("UPDATE \"Characters\" SET \"LearnedSkills\" = '{1001}' WHERE \"Class\" = 2;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LearnedSkills",
                table: "Characters");
        }
    }
}
