using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApolice.Modulos.Seguro.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarCodigoSubgrupo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "codigo",
                schema: "seguro",
                table: "apolice_subgrupo",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_apolice_subgrupo_apolice_codigo",
                schema: "seguro",
                table: "apolice_subgrupo",
                columns: new[] { "apolice_id", "codigo" },
                unique: true,
                filter: "deleted_at IS NULL AND codigo IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_apolice_subgrupo_codigo",
                schema: "seguro",
                table: "apolice_subgrupo",
                sql: "codigo IS NULL OR codigo ~ '^(0|[1-9][0-9]{0,29})$'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_apolice_subgrupo_apolice_codigo",
                schema: "seguro",
                table: "apolice_subgrupo");

            migrationBuilder.DropCheckConstraint(
                name: "ck_apolice_subgrupo_codigo",
                schema: "seguro",
                table: "apolice_subgrupo");

            migrationBuilder.DropColumn(
                name: "codigo",
                schema: "seguro",
                table: "apolice_subgrupo");
        }
    }
}
