using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace WebApolice.Modulos.Seguro.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ConfigurarCalculoCoberturasModulo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "revisao_calculo",
                schema: "seguro",
                table: "apolice_modulo_plano",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "tipo_taxa",
                schema: "seguro",
                table: "apolice_modulo_plano",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "basica_calculo",
                schema: "seguro",
                table: "apolice_modulo_cobertura",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "capital_fixo",
                schema: "seguro",
                table: "apolice_modulo_cobertura",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "capital_maximo",
                schema: "seguro",
                table: "apolice_modulo_cobertura",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "capital_minimo",
                schema: "seguro",
                table: "apolice_modulo_cobertura",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "passo_capital",
                schema: "seguro",
                table: "apolice_modulo_cobertura",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "percentual_basica",
                schema: "seguro",
                table: "apolice_modulo_cobertura",
                type: "numeric(9,4)",
                precision: 9,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "sorteios_mes",
                schema: "seguro",
                table: "apolice_modulo_cobertura",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tipo_capital",
                schema: "seguro",
                table: "apolice_modulo_cobertura",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "apolice_modulo_cobertura_capital",
                schema: "seguro",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    apolice_modulo_cobertura_id = table.Column<long>(type: "bigint", nullable: false),
                    valor = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_apolice_modulo_cobertura_capital", x => x.id);
                    table.CheckConstraint("ck_modulo_capital_opcao", "valor > 0");
                    table.ForeignKey(
                        name: "fk_apolice_modulo_cobertura_capital_apolice_modulo_cobertura_a",
                        column: x => x.apolice_modulo_cobertura_id,
                        principalSchema: "seguro",
                        principalTable: "apolice_modulo_cobertura",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "apolice_modulo_cobertura_faixa",
                schema: "seguro",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    apolice_modulo_cobertura_id = table.Column<long>(type: "bigint", nullable: false),
                    idade_de = table.Column<int>(type: "integer", nullable: false),
                    idade_ate = table.Column<int>(type: "integer", nullable: false),
                    taxa_por_mil = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_apolice_modulo_cobertura_faixa", x => x.id);
                    table.CheckConstraint("ck_modulo_faixa", "idade_de >= 0 AND idade_ate <= 120 AND idade_de <= idade_ate AND taxa_por_mil >= 0");
                    table.ForeignKey(
                        name: "fk_apolice_modulo_cobertura_faixa_apolice_modulo_cobertura_apo",
                        column: x => x.apolice_modulo_cobertura_id,
                        principalSchema: "seguro",
                        principalTable: "apolice_modulo_cobertura",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_modulo_tipo_taxa",
                schema: "seguro",
                table: "apolice_modulo_plano",
                sql: "tipo_taxa IS NULL OR tipo_taxa IN ('GLOBAL','COBERTURA')");

            migrationBuilder.CreateIndex(
                name: "ix_apolice_modulo_cobertura_apolice_modulo_plano_id",
                schema: "seguro",
                table: "apolice_modulo_cobertura",
                column: "apolice_modulo_plano_id",
                unique: true,
                filter: "basica_calculo AND ativo AND deleted_at IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_modulo_capital_basica",
                schema: "seguro",
                table: "apolice_modulo_cobertura",
                sql: "(NOT basica_calculo OR tipo_capital = 'BASICA') AND (tipo_capital IS DISTINCT FROM 'BASICA' OR basica_calculo)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_modulo_capital_tipo",
                schema: "seguro",
                table: "apolice_modulo_cobertura",
                sql: "tipo_capital IS NULL OR tipo_capital IN ('BASICA','PERCENTUAL','FIXO')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_modulo_capital_valores",
                schema: "seguro",
                table: "apolice_modulo_cobertura",
                sql: "(capital_minimo IS NULL OR capital_minimo > 0) AND (capital_maximo IS NULL OR capital_maximo >= capital_minimo) AND (passo_capital IS NULL OR passo_capital > 0) AND (capital_fixo IS NULL OR capital_fixo > 0) AND (percentual_basica IS NULL OR percentual_basica > 0) AND (sorteios_mes IS NULL OR sorteios_mes BETWEEN 1 AND 31)");

            migrationBuilder.CreateIndex(
                name: "ix_apolice_modulo_cobertura_capital_apolice_modulo_cobertura_i",
                schema: "seguro",
                table: "apolice_modulo_cobertura_capital",
                columns: new[] { "apolice_modulo_cobertura_id", "valor" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_apolice_modulo_cobertura_faixa_apolice_modulo_cobertura_id_",
                schema: "seguro",
                table: "apolice_modulo_cobertura_faixa",
                columns: new[] { "apolice_modulo_cobertura_id", "idade_de" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM seguro.apolice_modulo_plano WHERE tipo_taxa IS NOT NULL)
                        OR EXISTS (SELECT 1 FROM seguro.apolice_modulo_cobertura WHERE tipo_capital IS NOT NULL)
                    THEN RAISE EXCEPTION 'Rollback bloqueado: existem regras de cálculo cadastradas nos Módulos.';
                    END IF;
                END $$;
                """);
            migrationBuilder.DropTable(
                name: "apolice_modulo_cobertura_capital",
                schema: "seguro");

            migrationBuilder.DropTable(
                name: "apolice_modulo_cobertura_faixa",
                schema: "seguro");

            migrationBuilder.DropCheckConstraint(
                name: "ck_modulo_tipo_taxa",
                schema: "seguro",
                table: "apolice_modulo_plano");

            migrationBuilder.DropIndex(
                name: "ix_apolice_modulo_cobertura_apolice_modulo_plano_id",
                schema: "seguro",
                table: "apolice_modulo_cobertura");

            migrationBuilder.DropCheckConstraint(
                name: "ck_modulo_capital_basica",
                schema: "seguro",
                table: "apolice_modulo_cobertura");

            migrationBuilder.DropCheckConstraint(
                name: "ck_modulo_capital_tipo",
                schema: "seguro",
                table: "apolice_modulo_cobertura");

            migrationBuilder.DropCheckConstraint(
                name: "ck_modulo_capital_valores",
                schema: "seguro",
                table: "apolice_modulo_cobertura");

            migrationBuilder.DropColumn(
                name: "revisao_calculo",
                schema: "seguro",
                table: "apolice_modulo_plano");

            migrationBuilder.DropColumn(
                name: "tipo_taxa",
                schema: "seguro",
                table: "apolice_modulo_plano");

            migrationBuilder.DropColumn(
                name: "basica_calculo",
                schema: "seguro",
                table: "apolice_modulo_cobertura");

            migrationBuilder.DropColumn(
                name: "capital_fixo",
                schema: "seguro",
                table: "apolice_modulo_cobertura");

            migrationBuilder.DropColumn(
                name: "capital_maximo",
                schema: "seguro",
                table: "apolice_modulo_cobertura");

            migrationBuilder.DropColumn(
                name: "capital_minimo",
                schema: "seguro",
                table: "apolice_modulo_cobertura");

            migrationBuilder.DropColumn(
                name: "passo_capital",
                schema: "seguro",
                table: "apolice_modulo_cobertura");

            migrationBuilder.DropColumn(
                name: "percentual_basica",
                schema: "seguro",
                table: "apolice_modulo_cobertura");

            migrationBuilder.DropColumn(
                name: "sorteios_mes",
                schema: "seguro",
                table: "apolice_modulo_cobertura");

            migrationBuilder.DropColumn(
                name: "tipo_capital",
                schema: "seguro",
                table: "apolice_modulo_cobertura");
        }
    }
}
