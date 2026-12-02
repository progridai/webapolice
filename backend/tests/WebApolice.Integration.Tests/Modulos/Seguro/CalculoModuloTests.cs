using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebApolice.Integration.Tests.Setup;
using WebApolice.Modulos.Seguro.Application.Ports;
using WebApolice.Modulos.Seguro.Application.UseCases.Apolices.PlanoModulo;
using WebApolice.Modulos.Seguro.Domain.Modelos;
using WebApolice.Modulos.Seguro.Infrastructure.Persistence.Repositories;
using WebApolice.SharedKernel.Application.Exceptions;

namespace WebApolice.Integration.Tests.Modulos.Seguro;

[Collection("SeguroTests")]
public sealed class CalculoModuloTests(SeguroIntegrationTestFixture fixture) : IClassFixture<SeguroIntegrationTestFixture>
{
    private async Task<(Guid Apolice, Guid Modulo, PlanoModuloApoliceRepository Repo, CalculoModuloDados Dados)> Preparar()
    {
        var a = new ApoliceModel { PublicId = Guid.NewGuid(), Nome = "Apólice Cálculo", EstipulanteId = 1, SeguradoraId = 1, Ativo = true, DataInicioVigencia = new(2026, 1, 1) };
        fixture.DbContext.Add(a); await fixture.DbContext.SaveChangesAsync();
        var m = new ApoliceModuloModel { PublicId = Guid.NewGuid(), ApoliceId = a.Id, ModuloId = 1, Ativo = true };
        fixture.DbContext.Add(m); await fixture.DbContext.SaveChangesAsync();
        var repo = new PlanoModuloApoliceRepository(fixture.DbContext, new(fixture.Auditoria, new WebApolice.Auditoria.Infrastructure.RegistradorAuditoria(fixture.Auditoria), new Moq.Mock<WebApolice.Auditoria.Contracts.IContextoAuditoria>().Object));
        await repo.SalvarPlanoAsync(a.PublicId, m.PublicId, new() { Nome = "Plano" }, default);
        var ids = new List<Guid>();
        foreach (var nome in new[] { "Morte", "Invalidez", "Assistência" })
        {
            var cadastro = new Cobertura { Nome = nome, Ativo = true };
            fixture.DbContext.Add(cadastro); await fixture.DbContext.SaveChangesAsync();
            var c = await repo.SalvarCoberturaAsync(a.PublicId, m.PublicId, null, new() { CoberturaPublicId = cadastro.PublicId, PremioTitular = 3.21m, PremioConjuge = 0m }, default);
            ids.Add(c.PublicId);
        }
        var inicial = await repo.ObterCalculoAsync(a.PublicId, m.PublicId, default);
        Assert.False(inicial.Completa); Assert.Null(inicial.Dados.TipoTaxa);
        Assert.All(inicial.Dados.Coberturas, c => Assert.False(c.Basica));
        var dados = DadosValidos(ids);
        dados.Revisao = inicial.Dados.Revisao;
        return (a.PublicId, m.PublicId, repo, dados);
    }

    internal static CalculoModuloDados DadosValidos(IReadOnlyList<Guid>? ids = null) => new()
    {
        TipoTaxa = "GLOBAL", Coberturas = [
            new() { VinculoPublicId = ids?[0] ?? Guid.NewGuid(), Basica = true, TipoCapital = "BASICA", CapitalMinimo = 50000m, CapitalMaximo = 200000m, PassoCapital = 10000m,
                Capitais = [new(50000m), new(100000m)], Faixas = [new(14, 35, 0.5975m), new(36, 36, 0.6196m), new(40, 80, 0.763m)] },
            new() { VinculoPublicId = ids?[1] ?? Guid.NewGuid(), TipoCapital = "PERCENTUAL", PercentualBasica = 50m },
            new() { VinculoPublicId = ids?[2] ?? Guid.NewGuid(), TipoCapital = "FIXO", CapitalFixo = 5000m, SorteiosMes = 4 }
        ]
    };

    [Fact]
    public async Task SalvaELêRegrasSemModificarPremios_CatalogoOuPropostas()
    {
        var c = await Preparar();
        var propostas = await fixture.DbContext.Proposta.CountAsync();
        var salvo = await c.Repo.SalvarCalculoAsync(c.Apolice, c.Modulo, c.Dados, default);
        Assert.True(salvo.Completa); Assert.Equal(c.Dados.Revisao + 1, salvo.Dados.Revisao);
        fixture.DbContext.ChangeTracker.Clear();
        var lido = await c.Repo.ObterCalculoAsync(c.Apolice, c.Modulo, default);
        Assert.True(lido.Completa);
        var basica = Assert.Single(lido.Dados.Coberturas, c => c.Basica);
        Assert.Equal(3, basica.Faixas.Count); Assert.Equal(0.5975m, basica.Faixas[0].TaxaPorMil);
        Assert.Equal(2, basica.Capitais.Count);
        Assert.Equal(4, lido.Dados.Coberturas.Single(c => c.TipoCapital == "FIXO").SorteiosMes);
        Assert.All((await c.Repo.ObterAsync(c.Apolice, c.Modulo, default)).Plano!.Coberturas, c => Assert.Equal(3.21m, c.PremioTitular));
        Assert.Equal(propostas, await fixture.DbContext.Proposta.CountAsync());
        Assert.True(await fixture.Auditoria.RegistrosAuditoria.AnyAsync(r => r.Acao == "configurar_calculo"));
        Assert.False(fixture.DbContext.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task TrocaBasicaAtomicamenteERecusaRevisaoAntiga()
    {
        var c = await Preparar();
        var primeiro = await c.Repo.SalvarCalculoAsync(c.Apolice, c.Modulo, c.Dados, default);
        await Assert.ThrowsAsync<ValidacaoException>(() => c.Repo.SalvarCalculoAsync(c.Apolice, c.Modulo, c.Dados, default));
        c.Dados.Revisao = primeiro.Dados.Revisao;
        var antiga = c.Dados.Coberturas[0]; var nova = c.Dados.Coberturas[1];
        nova.Basica = true; nova.TipoCapital = "BASICA"; nova.PercentualBasica = null;
        nova.CapitalMinimo = antiga.CapitalMinimo; nova.CapitalMaximo = antiga.CapitalMaximo; nova.PassoCapital = antiga.PassoCapital; nova.Faixas = antiga.Faixas;
        antiga.Basica = false; antiga.TipoCapital = "PERCENTUAL"; antiga.PercentualBasica = 100m;
        antiga.CapitalMinimo = null; antiga.CapitalMaximo = null; antiga.PassoCapital = null; antiga.Capitais = []; antiga.Faixas = [];
        var salvo = await c.Repo.SalvarCalculoAsync(c.Apolice, c.Modulo, c.Dados, default);
        Assert.Equal(nova.VinculoPublicId, Assert.Single(salvo.Dados.Coberturas, c => c.Basica).VinculoPublicId);
    }

    [Fact]
    public async Task TaxasIndividuais_RecusaOutroModuloEIdadesSobrepostasSemAlterarDados()
    {
        var c = await Preparar();
        c.Dados.TipoTaxa = "COBERTURA";
        foreach (var cobertura in c.Dados.Coberturas) cobertura.Faixas = [new(0, 120, 0.12345678m)];
        var salvo = await c.Repo.SalvarCalculoAsync(c.Apolice, c.Modulo, c.Dados, default);
        Assert.All(salvo.Dados.Coberturas, v => Assert.Single(v.Faixas));
        await Assert.ThrowsAsync<ValidacaoException>(() => c.Repo.ObterCalculoAsync(Guid.NewGuid(), c.Modulo, default));
        c.Dados.Revisao = salvo.Dados.Revisao;
        c.Dados.Coberturas[1].Faixas.Add(new(120, 120, 1m));
        await Assert.ThrowsAsync<ValidacaoException>(() => c.Repo.SalvarCalculoAsync(c.Apolice, c.Modulo, c.Dados, default));
        Assert.Equal(salvo.Dados.Revisao, (await c.Repo.ObterCalculoAsync(c.Apolice, c.Modulo, default)).Dados.Revisao);
    }

    [Fact]
    public async Task BancoBloqueiaDuasBasicasEInativacaoRespeitaDependentes()
    {
        var c = await Preparar();
        await c.Repo.SalvarCalculoAsync(c.Apolice, c.Modulo, c.Dados, default);
        var outra = c.Dados.Coberturas[1].VinculoPublicId;
        var ex = await Assert.ThrowsAsync<PostgresException>(() => fixture.DbContext.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE seguro.apolice_modulo_cobertura SET basica_calculo = true, tipo_capital = 'BASICA' WHERE public_id = {outra}"));
        Assert.Equal("23505", ex.SqlState);
        var baseId = c.Dados.Coberturas[0].VinculoPublicId;
        var baseDto = (await c.Repo.ObterAsync(c.Apolice, c.Modulo, default)).Plano!.Coberturas.Single(v => v.PublicId == baseId);
        await Assert.ThrowsAsync<ValidacaoException>(() => c.Repo.SalvarCoberturaAsync(c.Apolice, c.Modulo, baseId, new()
        { CoberturaPublicId = baseDto.CoberturaPublicId, Ativo = false, PremioTitular = 3.21m, PremioConjuge = 0m }, default));
    }
}

public sealed class ValidacaoCalculoModuloTests
{
    [Theory]
    [InlineData("sem-basica")][InlineData("duas-basicas")][InlineData("percentual")]
    [InlineData("passo")][InlineData("opcao")][InlineData("sobreposicao")]
    [InlineData("taxa-precisao")][InlineData("capital-precisao")][InlineData("sem-taxa")]
    [InlineData("sorteio")][InlineData("duplicada")][InlineData("faixa-invertida")]
    public void RecusaConfiguracoesInvalidas(string caso)
    {
        var dados = CalculoModuloTests.DadosValidos(); var b = dados.Coberturas[0];
        switch (caso)
        {
            case "sem-basica": b.Basica = false; break;
            case "duas-basicas": dados.Coberturas[1].Basica = true; break;
            case "percentual": dados.Coberturas[1].PercentualBasica = 0; break;
            case "passo": b.PassoCapital = 0; break;
            case "opcao": b.Capitais.Add(new(60001)); break;
            case "sobreposicao": b.Faixas.Add(new(35, 40, 1)); break;
            case "taxa-precisao": b.Faixas = [new(0, 120, 0.123456789m)]; break;
            case "capital-precisao": b.CapitalMinimo = 0.001m; break;
            case "sem-taxa": b.Faixas = []; break;
            case "sorteio": b.SorteiosMes = 0; break;
            case "duplicada": dados.Coberturas[1].VinculoPublicId = b.VinculoPublicId; break;
            case "faixa-invertida": b.Faixas = [new(40, 30, 1)]; break;
        }
        Assert.Throws<ValidacaoException>(() => ValidacaoCalculoModulo.Validar(dados));
    }

    [Fact]
    public void AceitaTaxaZeroIdadeUnicaELacunasExplicitamente()
    {
        var dados = CalculoModuloTests.DadosValidos();
        dados.Coberturas[0].Faixas = [new(0, 0, 0), new(120, 120, 0.12345678m)];
        dados.Coberturas[2].SorteiosMes = 60;
        ValidacaoCalculoModulo.Validar(dados);
    }
}
