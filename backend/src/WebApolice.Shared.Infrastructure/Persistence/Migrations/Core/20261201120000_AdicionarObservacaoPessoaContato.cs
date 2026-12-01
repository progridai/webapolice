using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApolice.Shared.Infrastructure.Persistence.Migrations.Core
{
    /// <inheritdoc />
    public partial class AdicionarObservacaoPessoaContato : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "observacao",
                schema: "core",
                table: "pessoa_contato",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "observacao",
                schema: "core",
                table: "pessoa_contato");
        }
    }
}
