using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WebApolice.Integration.Tests.Setup;
using WebApolice.Modulos.Seguranca.Application.Authorization;
using WebApolice.Modulos.Seguranca.Domain.Relacionamentos;
using WebApolice.Modulos.Seguranca.Infrastructure.Authorization;
using WebApolice.Modulos.Seguranca.Infrastructure.Migrations;
using WebApolice.Modulos.Seguranca.Infrastructure.Persistence.Queries;

namespace WebApolice.Integration.Tests.Modulos.Seguranca;

public sealed class ComteleCatalogoMigrationTests(SegurancaIntegrationTestFixture fixture)
    : IClassFixture<SegurancaIntegrationTestFixture>
{
    private const string CodigoRecurso = "COMTELE";
    private const string CodigoPermissao = PermissoesSeguranca.Crm.Comtele.Utilizar;

    [Fact]
    public async Task ComteleApareceEmModulosECatalogoSemHabilitacaoOuConcessaoInicial()
    {
        var db = fixture.DbContext;
        var consultas = new ConsultasSeguranca(db);
        var modulos = await consultas.ListarModulosAsync(default);
        var crm = Assert.Single(modulos, m => m.Codigo == "CRM");
        var recurso = Assert.Single(crm.Recursos, r => r.Codigo == CodigoRecurso);
        Assert.Equal("Comtele", recurso.Nome);
        Assert.True(recurso.Ativo);
        Assert.False(recurso.Habilitado);
        Assert.Equal(30, await db.Recursos.Where(r => r.PublicId == recurso.PublicId).Select(r => r.Ordem).SingleAsync());

        var catalogo = await consultas.ListarCatalogoAsync(default);
        var crmNoCatalogo = Assert.Single(catalogo, m => m.Codigo == "CRM");
        var recursoNoCatalogo = Assert.Single(crmNoCatalogo.Recursos, r => r.Codigo == CodigoRecurso);
        Assert.Equal(recurso.PublicId, recursoNoCatalogo.PublicId);
        Assert.Equal("Comtele", recursoNoCatalogo.Nome);
        var permissao = Assert.Single(recursoNoCatalogo.Permissoes);
        Assert.Equal(CodigoPermissao, permissao.Codigo);
        Assert.Equal("Utilizar", permissao.Nome);
        Assert.True(await db.Permissoes.AnyAsync(p => p.PublicId == permissao.PublicId && p.Ativo));
        Assert.False(await db.PerfisPermissoes.AnyAsync(pp => pp.Permissao.PublicId == permissao.PublicId));
    }

    [Fact]
    public async Task ReexecutarCargaPreservaHabilitacaoERollbackRemoveApenasComtele()
    {
        var db = fixture.DbContext;
        await using var transacao = await db.Database.BeginTransactionAsync();
        var recursos = db.Recursos.Where(r => r.Modulo.Codigo == "CRM" && r.Codigo == CodigoRecurso);
        await db.Modulos.Where(m => m.Codigo == "CRM")
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Habilitado, true));
        await recursos.ExecuteUpdateAsync(s => s.SetProperty(r => r.Habilitado, true));

        var migration = new AdicionarRecursoComteleCrm();
        var geradorSql = db.GetService<IMigrationsSqlGenerator>();
        foreach (var comando in geradorSql.Generate(migration.UpOperations, db.Model))
            await db.Database.ExecuteSqlRawAsync(comando.CommandText);

        var catalogo = new DisponibilidadeCatalogo(db);
        Assert.True(await catalogo.PermissaoDisponivelAsync(CodigoPermissao, default));

        var permissaoId = await db.Permissoes.Where(p => p.Codigo == CodigoPermissao).Select(p => p.Id).SingleAsync();
        var perfilId = await db.Perfis.Where(p => p.Codigo == "ADMINISTRATIVO").Select(p => p.Id).SingleAsync();
        var concessao = db.PerfisPermissoes.Add(new PerfilPermissao(perfilId, permissaoId, null));
        await db.SaveChangesAsync();
        concessao.State = EntityState.Detached;

        foreach (var comando in geradorSql.Generate(migration.DownOperations, db.Model))
            await db.Database.ExecuteSqlRawAsync(comando.CommandText);

        Assert.False(await db.PerfisPermissoes.AnyAsync(pp => pp.PermissaoId == permissaoId));
        Assert.False(await recursos.AnyAsync());
        Assert.False(await db.Permissoes.AnyAsync(p => p.Codigo == CodigoPermissao));
        Assert.True(await db.Permissoes.AnyAsync(p => p.Codigo == PermissoesSeguranca.Crm.Acessar));
        Assert.True(await db.Permissoes.AnyAsync(p => p.Codigo == PermissoesSeguranca.Crm.Assertiva.Utilizar));
        Assert.True(await db.Permissoes.AnyAsync(p => p.Codigo == PermissoesSeguranca.Crm.DiscadorVoip.Utilizar));
        await transacao.RollbackAsync();
    }
}
