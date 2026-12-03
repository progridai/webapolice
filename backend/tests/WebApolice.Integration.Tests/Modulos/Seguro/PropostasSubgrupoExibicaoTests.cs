using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WebApolice.Auditoria.Infrastructure;
using WebApolice.Integration.Tests.Setup;
using WebApolice.Modulos.Cadastro.Infrastructure.Persistence.Queries;
using WebApolice.Modulos.Seguro.Application.UseCases.Propostas.RevisarCondicoes;
using WebApolice.Modulos.Seguro.Domain.Modelos;
using WebApolice.Modulos.Seguro.Infrastructure.Persistence.Repositories;

namespace WebApolice.Integration.Tests.Modulos.Seguro;

public partial class PropostasPostgresTests
{
    [Theory]
    [InlineData("123456789012345678901234567890", "Filial Atual (123456789012345678901234567890)")]
    [InlineData(null, "Filial Atual")]
    public async Task SubgrupoExibicao_DetalheAtualizaIdentificacaoSemRegravarSnapshotOuAuditoria(string? codigoAtual, string esperado)
    {
        var (command, codigo, _) = await PrepararModuloAsync();
        var id = await CriarHandler(codigo, new RegistradorAuditoria(fixture.Auditoria)).Handle(command, default);
        var repository = new PropostasRepository(fixture.DbContext, new ClientesPropostas(fixture.Cadastro));
        var antes = await repository.ObterDetalheAsync(id, default);
        Assert.NotNull(antes);
        Assert.Equal("Subgrupo da Adesão", antes.SubgrupoNomeRegistrado);
        var snapshot = await AssinaturaFamiliaReinclusaoAsync(id);
        var auditoria = JsonSerializer.Serialize(await fixture.Auditoria.RegistrosAuditoria.AsNoTracking()
            .Where(a => a.RecursoId == id.ToString()).OrderBy(a => a.Id).ToListAsync());

        var proposta = await fixture.DbContext.Proposta.Include(p => p.ApoliceSubgrupo).SingleAsync(p => p.PublicId == id);
        proposta.ApoliceSubgrupo!.Nome = "Filial Atual";
        proposta.ApoliceSubgrupo.Codigo = codigoAtual;
        await fixture.DbContext.SaveChangesAsync();
        fixture.DbContext.ChangeTracker.Clear();
        var depois = await repository.ObterDetalheAsync(id, default);
        Assert.NotNull(depois);
        Assert.Equal(snapshot, await AssinaturaFamiliaReinclusaoAsync(id));
        Assert.Equal(auditoria, JsonSerializer.Serialize(await fixture.Auditoria.RegistrosAuditoria.AsNoTracking()
            .Where(a => a.RecursoId == id.ToString()).OrderBy(a => a.Id).ToListAsync()));
        Assert.Equal("Subgrupo da Adesão", depois.SubgrupoNomeRegistrado);
        var json = SubgrupoExibicaoJsonAssert.Serializar(depois);
        SubgrupoExibicaoJsonAssert.Texto(json, "subgrupoNomeRegistrado", "Subgrupo da Adesão");
        SubgrupoExibicaoJsonAssert.Texto(json, "subgrupoExibicao", esperado);
        SubgrupoExibicaoJsonAssert.Texto(SubgrupoExibicaoJsonAssert.Serializar(antes), "subgrupoExibicao", "Subgrupo da Adesão");
    }

    [Theory]
    [InlineData("7", "Destino (7)")]
    [InlineData(null, "Destino")]
    public async Task SubgrupoExibicao_OpcoesEnriquecemSubgruposSemAlterarModulos(string? codigo, string esperado)
    {
        var (_, id, status) = await PrepararRevisaoAsync();
        var p = await fixture.DbContext.Proposta.AsNoTracking().SingleAsync(p => p.PublicId == id);
        var subgrupo = new ApoliceSubgrupoModel
        {
            PublicId = Guid.NewGuid(), ApoliceId = p.ApoliceId!.Value, Nome = "Destino", Codigo = codigo, Ativo = true
        };
        fixture.DbContext.Add(subgrupo);
        await fixture.DbContext.SaveChangesAsync();
        fixture.DbContext.ChangeTracker.Clear();
        var handler = new OpcoesCondicoesHandler(
            new PropostasRepository(fixture.DbContext, new ClientesPropostas(fixture.Cadastro)),
            new ClientesPropostas(fixture.Cadastro), SeguroPersistenciaTestes.ConsultasCadastro(fixture.DbContext),
            ConfigConfirmacao(status), new RelogioPropostas());
        var resposta = await handler.Handle(new(id), default);
        var json = SubgrupoExibicaoJsonAssert.Serializar(resposta);
        var opcao = Assert.Single(json.GetProperty("subgrupos").EnumerateArray(),
            s => s.GetProperty("publicId").GetGuid() == subgrupo.PublicId);
        foreach (var modulo in json.GetProperty("modulos").EnumerateArray())
        {
            Assert.Equal(new[] { "nome", "publicId" }, modulo.EnumerateObject().Select(o => o.Name).Order().ToArray());
        }
        SubgrupoExibicaoJsonAssert.Texto(opcao, "nome", "Destino");
        SubgrupoExibicaoJsonAssert.Texto(opcao, "codigo", codigo);
        SubgrupoExibicaoJsonAssert.Texto(opcao, "nomeExibicao", esperado);
    }

    [Fact]
    public async Task SubgrupoExibicao_ComparacaoUsaAtualVinculadoEDestinoSelecionadoSemAlterarSnapshot()
    {
        var (dados, id, codigo) = await PrepararRevisaoAsync();
        var p = await fixture.DbContext.Proposta.Include(p => p.ApoliceSubgrupo).SingleAsync(p => p.PublicId == id);
        p.ApoliceSubgrupo!.Nome = "Cadastro Atual";
        p.ApoliceSubgrupo.Codigo = "41";
        var destino = new ApoliceSubgrupoModel
        {
            PublicId = Guid.NewGuid(), ApoliceId = p.ApoliceId!.Value, Nome = "Destino", Codigo = "82", Ativo = true
        };
        fixture.DbContext.Add(destino);
        await fixture.DbContext.SaveChangesAsync();
        fixture.DbContext.ChangeTracker.Clear();
        var snapshot = await AssinaturaFamiliaReinclusaoAsync(id);
        var comparacao = await Comparador(codigo, new RelogioPropostas()).Handle(
            new(id, dados with { SubgrupoPublicId = destino.PublicId }), default);
        Assert.Equal(snapshot, await AssinaturaFamiliaReinclusaoAsync(id));
        Assert.Equal("Subgrupo da Adesão", comparacao.Atual.SubgrupoNomeRegistrado);
        Assert.Equal(dados.SubgrupoPublicId, comparacao.Atual.SubgrupoPublicId);
        Assert.Equal(destino.PublicId, comparacao.Modulo.SubgrupoPublicId);
        Assert.Equal(destino.PublicId, comparacao.MantendoAjustes.SubgrupoPublicId);
        Assert.Equal("Destino", comparacao.Modulo.SubgrupoNomeRegistrado);
        Assert.Equal("Destino", comparacao.MantendoAjustes.SubgrupoNomeRegistrado);
        var json = SubgrupoExibicaoJsonAssert.Serializar(comparacao);
        SubgrupoExibicaoJsonAssert.Texto(json.GetProperty("atual"), "subgrupoExibicao", "Cadastro Atual (41)");
        SubgrupoExibicaoJsonAssert.Texto(json.GetProperty("modulo"), "subgrupoExibicao", "Destino (82)");
        SubgrupoExibicaoJsonAssert.Texto(json.GetProperty("mantendoAjustes"), "subgrupoExibicao", "Destino (82)");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SubgrupoExibicao_CodigoAlteradoNaoMudaHashDiferencasOuCamposCanonicos(bool comDiferencasDeNegocio)
    {
        SelecaoCondicoes dados;
        Guid id;
        string codigo;
        if (comDiferencasDeNegocio)
        {
            (dados, id, codigo) = await PrepararRevisaoAsync();
        }
        else
        {
            var preparacao = await PrepararModuloAsync();
            codigo = preparacao.Codigo;
            id = await CriarHandler(codigo, new RegistradorAuditoria(fixture.Auditoria)).Handle(preparacao.Command, default);
            var p = await fixture.DbContext.Proposta.Include(p => p.ApoliceModulo).Include(p => p.ApoliceSubgrupo)
                .SingleAsync(p => p.PublicId == id);
            dados = new(p.RevisaoPreenchimento, p.ApoliceModulo!.PublicId, p.ApoliceSubgrupo!.PublicId);
        }
        var subgrupo = await fixture.DbContext.ApoliceSubgrupos.SingleAsync(s => s.PublicId == dados.SubgrupoPublicId);
        subgrupo.Codigo = "41";
        await fixture.DbContext.SaveChangesAsync();
        fixture.DbContext.ChangeTracker.Clear();
        var snapshot = await AssinaturaFamiliaReinclusaoAsync(id);
        var comparador = Comparador(codigo, new RelogioPropostas());
        var antes = await comparador.Handle(new(id, dados), default);
        Assert.Equal(comDiferencasDeNegocio, antes.AlteracaoModulo);
        Assert.Equal(comDiferencasDeNegocio, antes.AlteracaoMantendoAjustes);
        subgrupo = await fixture.DbContext.ApoliceSubgrupos.SingleAsync(s => s.PublicId == dados.SubgrupoPublicId);
        subgrupo.Codigo = "82";
        await fixture.DbContext.SaveChangesAsync();
        fixture.DbContext.ChangeTracker.Clear();
        var depois = await comparador.Handle(new(id, dados), default);
        Assert.Equal(antes.Comparacao, depois.Comparacao);
        Assert.Equal(antes.AlteracaoModulo, depois.AlteracaoModulo);
        Assert.Equal(antes.AlteracaoMantendoAjustes, depois.AlteracaoMantendoAjustes);
        Assert.Equal(antes.RevisaoPreenchimento, depois.RevisaoPreenchimento);
        Assert.Equal(snapshot, await AssinaturaFamiliaReinclusaoAsync(id));
        var jsonAntes = SubgrupoExibicaoJsonAssert.Serializar(antes);
        var jsonDepois = SubgrupoExibicaoJsonAssert.Serializar(depois);
        foreach (var chave in new[] { "atual", "modulo", "mantendoAjustes" })
        {
            var anterior = jsonAntes.GetProperty(chave);
            var atual = jsonDepois.GetProperty(chave);
            // Todos os campos anteriores, inclusive aninhados, permanecem idênticos; só a apresentação muda.
            Assert.Equal(
                anterior.EnumerateObject().Where(o => o.Name != "subgrupoExibicao").Select(o => (o.Name, o.Value.GetRawText())).ToArray(),
                atual.EnumerateObject().Where(o => o.Name != "subgrupoExibicao").Select(o => (o.Name, o.Value.GetRawText())).ToArray());
            SubgrupoExibicaoJsonAssert.Texto(anterior, "subgrupoExibicao", "Subgrupo da Adesão (41)");
            SubgrupoExibicaoJsonAssert.Texto(atual, "subgrupoExibicao", "Subgrupo da Adesão (82)");
        }
    }
}
