using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApolice.Modulos.Seguro.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PermitirQuantidadePositivaSorteios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_modulo_capital_valores",
                schema: "seguro",
                table: "apolice_modulo_cobertura");

            migrationBuilder.AddCheckConstraint(
                name: "ck_modulo_capital_valores",
                schema: "seguro",
                table: "apolice_modulo_cobertura",
                sql: "(capital_minimo IS NULL OR capital_minimo > 0) AND (capital_maximo IS NULL OR capital_maximo >= capital_minimo) AND (passo_capital IS NULL OR passo_capital > 0) AND (capital_fixo IS NULL OR capital_fixo > 0) AND (percentual_basica IS NULL OR percentual_basica > 0) AND (sorteios_mes IS NULL OR sorteios_mes > 0)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_modulo_capital_valores",
                schema: "seguro",
                table: "apolice_modulo_cobertura");

            migrationBuilder.AddCheckConstraint(
                name: "ck_modulo_capital_valores",
                schema: "seguro",
                table: "apolice_modulo_cobertura",
                sql: "(capital_minimo IS NULL OR capital_minimo > 0) AND (capital_maximo IS NULL OR capital_maximo >= capital_minimo) AND (passo_capital IS NULL OR passo_capital > 0) AND (capital_fixo IS NULL OR capital_fixo > 0) AND (percentual_basica IS NULL OR percentual_basica > 0) AND (sorteios_mes IS NULL OR sorteios_mes BETWEEN 1 AND 31)");
        }
    }
}
