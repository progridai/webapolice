using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WebApolice.Modulos.Seguranca.Infrastructure.Persistence;

namespace WebApolice.Modulos.Seguranca.Infrastructure.Migrations;

[DbContext(typeof(SegurancaDbContext))]
[Migration("20261130120000_AdicionarRecursoComteleCrm")]
public sealed class AdicionarRecursoComteleCrm : Migration
{
    private static readonly Guid RecursoId = Guid.Parse("9dd36388-bc76-4477-b8da-c049becb126d");
    private static readonly Guid PermissaoId = Guid.Parse("8ede7ca8-6772-46b1-a65c-935e5ffe0c2e");

    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql($"""
        DO $$
        DECLARE
            modulo_crm_id bigint;
            recurso_comtele_id bigint;
        BEGIN
            SELECT id INTO STRICT modulo_crm_id
            FROM seguranca.modulo WHERE codigo = 'CRM';

            INSERT INTO seguranca.recurso (public_id, modulo_id, nome, codigo, ordem, ativo, habilitado)
            VALUES ('{RecursoId}', modulo_crm_id, 'Comtele', 'COMTELE', 30, true, false)
            ON CONFLICT (public_id) DO NOTHING;

            SELECT id INTO STRICT recurso_comtele_id
            FROM seguranca.recurso
            WHERE public_id = '{RecursoId}' AND modulo_id = modulo_crm_id AND codigo = 'COMTELE';

            INSERT INTO seguranca.permissao (public_id, recurso_id, nome, codigo, descricao, ativo)
            VALUES ('{PermissaoId}', recurso_comtele_id, 'Utilizar', 'crm.comtele.utilizar',
                    'Permite utilizar a integração com a Comtele no CRM.', true)
            ON CONFLICT (public_id) DO NOTHING;
        END $$;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql($"""
        DELETE FROM seguranca.perfil_permissao pp
        USING seguranca.permissao p
        WHERE pp.permissao_id = p.id AND p.public_id = '{PermissaoId}';

        DELETE FROM seguranca.permissao WHERE public_id = '{PermissaoId}';
        DELETE FROM seguranca.recurso WHERE public_id = '{RecursoId}';
        """);
}
