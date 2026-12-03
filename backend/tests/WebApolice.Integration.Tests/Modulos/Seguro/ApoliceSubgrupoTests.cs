using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WebApolice.Integration.Tests.Setup;
using WebApolice.Modulos.Seguro.Application.UseCases.Apolices;
using WebApolice.Modulos.Seguro.Application.UseCases.Apolices.CriarSubgrupo;
using WebApolice.Modulos.Seguro.Application.UseCases.Apolices.AlterarSubgrupo;
using WebApolice.Modulos.Seguro.Application.UseCases.Apolices.InativarSubgrupo;
using WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ListarSubgrupos;
using WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ObterSubgrupo;
using WebApolice.Modulos.Seguro.Infrastructure.Persistence.Queries;
using WebApolice.Modulos.Seguro.Domain.Modelos;
using WebApolice.SharedKernel.Application.Exceptions;
using Xunit;

namespace WebApolice.Integration.Tests.Modulos.Seguro;

/// <summary>
/// Testes de integração para Subgrupos da Apólice.
/// Subgrupo é uma divisão contextual da Apólice — não é cadastro global.
/// O sistema não interpreta o nome: "Matriz", "Filial", "Débito em Conta"
/// são apenas identificações funcionais definidas pelo negócio.
/// </summary>
[Collection("SeguroTests")]
public class ApoliceSubgrupoTests : IClassFixture<SeguroIntegrationTestFixture>
{
    private readonly SeguroIntegrationTestFixture _fixture;

    public ApoliceSubgrupoTests(SeguroIntegrationTestFixture fixture)
    {
        _fixture = fixture;
    }

    private ApoliceModel CriarApolice(string nome = "Apólice Subgrupo Teste") =>
        new ApoliceModel
        {
            PublicId = Guid.NewGuid(),
            EstipulanteId = 1,
            SeguradoraId = 1,
            Nome = nome,
            DataInicioVigencia = new DateOnly(2025, 1, 1)
        };

    // ── Criação ────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("-1")]
    [InlineData("1.2")]
    [InlineData("1e3")]
    [InlineData("１２")]
    [InlineData("1234567890123456789012345678901")]
    public void CodigoInvalido_DeveSerRecusado(string? codigo)
    {
        Assert.Throws<ValidacaoException>(() => CodigoSubgrupo.Normalizar(codigo));
    }

    [Fact]
    public async Task Codigo_DeveSerUnicoPorApolice_InclusiveInativos()
    {
        var a = CriarApolice();
        var b = CriarApolice();
        _fixture.DbContext.AddRange(a, b);
        await _fixture.DbContext.SaveChangesAsync();
        var criar = new CriarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);
        Task<Guid> Salvar(Guid apolice, string codigo) => criar.Handle(new()
        {
            ApolicePublicId = apolice, Nome = "Matriz", Codigo = codigo,
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId
        }, CancellationToken.None);

        var id = await Salvar(a.PublicId, "001");
        Assert.Equal("1", (await _fixture.DbContext.ApoliceSubgrupos.SingleAsync(s => s.PublicId == id)).Codigo);
        await Salvar(b.PublicId, "1");
        await Assert.ThrowsAsync<ValidacaoException>(() => Salvar(a.PublicId, "01"));
        await new AlterarSubgrupoApoliceHandler(_fixture.SubgruposCadastro).Handle(new()
        {
            ApolicePublicId = a.PublicId, SubgrupoPublicId = id, Nome = "Filial", Codigo = "1",
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId
        }, CancellationToken.None);
        var outro = await Salvar(a.PublicId, "2");
        await Assert.ThrowsAsync<ValidacaoException>(() => new AlterarSubgrupoApoliceHandler(_fixture.SubgruposCadastro).Handle(new()
        {
            ApolicePublicId = a.PublicId, SubgrupoPublicId = outro, Nome = "Outra", Codigo = "01",
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId
        }, CancellationToken.None));
        await new InativarSubgrupoApoliceHandler(_fixture.SubgruposCadastro).Handle(new()
        {
            ApolicePublicId = a.PublicId, SubgrupoPublicId = id
        }, CancellationToken.None);
        await Assert.ThrowsAsync<ValidacaoException>(() => Salvar(a.PublicId, "1"));
    }

    [Fact]
    public async Task Banco_DeveImpedirDuplicidadeEFormatoInvalido()
    {
        var a = CriarApolice();
        _fixture.DbContext.Add(a);
        await _fixture.DbContext.SaveChangesAsync();
        var s = new ApoliceSubgrupoModel { PublicId = Guid.NewGuid(), ApoliceId = a.Id, Nome = "Matriz", Codigo = "9" };
        _fixture.DbContext.Add(s);
        await _fixture.DbContext.SaveChangesAsync();
        await Assert.ThrowsAsync<Npgsql.PostgresException>(() => _fixture.DbContext.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE seguro.apolice_subgrupo SET codigo = '1a' WHERE public_id = {s.PublicId}"));
        var duplicado = new ApoliceSubgrupoModel { PublicId = Guid.NewGuid(), ApoliceId = a.Id, Nome = "Filial", Codigo = "9" };
        _fixture.DbContext.Add(duplicado);
        await Assert.ThrowsAsync<DbUpdateException>(() => _fixture.DbContext.SaveChangesAsync());
        _fixture.DbContext.Entry(duplicado).State = EntityState.Detached;
        s.DeletedAt = DateTimeOffset.UtcNow;
        await _fixture.DbContext.SaveChangesAsync();
        _fixture.DbContext.Add(duplicado);
        await _fixture.DbContext.SaveChangesAsync();
    }

    [Fact]
    public async Task CriarSubgrupo_ComNome_DeveRetornarPublicId()
    {
        var apolice = CriarApolice("Apólice Criar Sub 1");
        _fixture.DbContext.Apolices.Add(apolice);
        await _fixture.DbContext.SaveChangesAsync();

        var handler = new CriarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);
        var command = new CriarSubgrupoApoliceCommand
        {
            Codigo = "1",
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId,
            ApolicePublicId = apolice.PublicId,
            Nome = "Matriz"
        };

        var publicId = await handler.Handle(command, CancellationToken.None);

        publicId.Should().NotBeEmpty();

        var subgrupo = await _fixture.DbContext.ApoliceSubgrupos
            .FirstOrDefaultAsync(s => s.PublicId == publicId);

        subgrupo.Should().NotBeNull();
        subgrupo!.Nome.Should().Be("Matriz");
        subgrupo.Ativo.Should().BeTrue();
        subgrupo.ApoliceId.Should().Be(apolice.Id);
        subgrupo.Observacao.Should().BeNull();
    }

    [Fact]
    public async Task CriarSubgrupo_ComNomeEObservacao_DevePersistirAmbos()
    {
        var apolice = CriarApolice("Apólice Criar Sub 2");
        _fixture.DbContext.Apolices.Add(apolice);
        await _fixture.DbContext.SaveChangesAsync();

        var handler = new CriarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);
        var command = new CriarSubgrupoApoliceCommand
        {
            Codigo = "2",
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId,
            ApolicePublicId = apolice.PublicId,
            Nome = "Filial Centro",
            Observacao = "Filial localizada no centro da cidade."
        };

        var publicId = await handler.Handle(command, CancellationToken.None);

        var subgrupo = await _fixture.DbContext.ApoliceSubgrupos
            .FirstOrDefaultAsync(s => s.PublicId == publicId);

        subgrupo!.Nome.Should().Be("Filial Centro");
        subgrupo.Observacao.Should().Be("Filial Localizada no Centro da Cidade.");
    }

    [Fact]
    public async Task CriarSubgrupo_NomeVazio_DeveLancarValidacaoException()
    {
        var apolice = CriarApolice("Apólice Criar Sub Vazio");
        _fixture.DbContext.Apolices.Add(apolice);
        await _fixture.DbContext.SaveChangesAsync();

        var handler = new CriarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);
        var command = new CriarSubgrupoApoliceCommand
        {
            Codigo = "3",
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId,
            ApolicePublicId = apolice.PublicId,
            Nome = ""
        };

        Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<ValidacaoException>()
            .WithMessage("*nome*obrigatório*");
    }

    [Fact]
    public async Task CriarSubgrupo_ApoliceInexistente_DeveLancarValidacaoException()
    {
        var handler = new CriarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);
        var command = new CriarSubgrupoApoliceCommand
        {
            Codigo = "4",
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId,
            ApolicePublicId = Guid.NewGuid(), // apólice que não existe
            Nome = "Subgrupo Órfão"
        };

        Func<Task> act = async () => await handler.Handle(command, CancellationToken.None);
        await act.Should().ThrowAsync<ValidacaoException>()
            .WithMessage("*Apólice*não encontrada*");
    }

    // ── Isolamento entre Apólices ──────────────────────────────────────────

    [Fact]
    public async Task IsolamentoPorApolice_SubgrupoNaoAcessivelPorOutraApolice()
    {
        var apolice1 = CriarApolice("Apólice A - Isolamento");
        var apolice2 = CriarApolice("Apólice B - Isolamento");
        _fixture.DbContext.Apolices.AddRange(apolice1, apolice2);
        await _fixture.DbContext.SaveChangesAsync();

        // Cria Subgrupo na Apólice A
        var criarHandler = new CriarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);
        var publicIdSub = await criarHandler.Handle(new CriarSubgrupoApoliceCommand
        {
            Codigo = "5",
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId,
            ApolicePublicId = apolice1.PublicId,
            Nome = "Funcionários"
        }, CancellationToken.None);

        // Tenta alterar o Subgrupo usando contexto da Apólice B
        var alterarHandler = new AlterarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);
        Func<Task> act = async () => await alterarHandler.Handle(new AlterarSubgrupoApoliceCommand
        {
            Codigo = "6",
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId,
            ApolicePublicId = apolice2.PublicId, // outra apólice!
            SubgrupoPublicId = publicIdSub,
            Nome = "Tentativa Indevida"
        }, CancellationToken.None);

        await act.Should().ThrowAsync<ValidacaoException>()
            .WithMessage("*não encontrado*");
    }

    // ── Alteração ─────────────────────────────────────────────────────────

    [Fact]
    public async Task AlterarSubgrupo_ComNovoNome_DeveAtualizar()
    {
        var apolice = CriarApolice("Apólice Alterar Sub");
        _fixture.DbContext.Apolices.Add(apolice);
        await _fixture.DbContext.SaveChangesAsync();

        var criarHandler = new CriarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);
        var publicId = await criarHandler.Handle(new CriarSubgrupoApoliceCommand
        {
            Codigo = "7",
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId,
            ApolicePublicId = apolice.PublicId,
            Nome = "Nome Original"
        }, CancellationToken.None);

        var alterarHandler = new AlterarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);
        await alterarHandler.Handle(new AlterarSubgrupoApoliceCommand
        {
            Codigo = "8",
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId,
            ApolicePublicId = apolice.PublicId,
            SubgrupoPublicId = publicId,
            Nome = "Nome Atualizado",
            Observacao = "Observação nova"
        }, CancellationToken.None);

        var subgrupo = await _fixture.DbContext.ApoliceSubgrupos
            .FirstOrDefaultAsync(s => s.PublicId == publicId);

        subgrupo!.Nome.Should().Be("Nome Atualizado");
        subgrupo.Observacao.Should().Be("Observação Nova");
    }

    [Fact]
    public async Task AlterarSubgrupo_NomeVazio_DeveLancarValidacaoException()
    {
        var apolice = CriarApolice("Apólice Alterar Sub Vazio");
        _fixture.DbContext.Apolices.Add(apolice);
        await _fixture.DbContext.SaveChangesAsync();

        var criarHandler = new CriarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);
        var publicId = await criarHandler.Handle(new CriarSubgrupoApoliceCommand
        {
            Codigo = "9",
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId,
            ApolicePublicId = apolice.PublicId,
            Nome = "Nome Valido"
        }, CancellationToken.None);

        var alterarHandler = new AlterarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);
        Func<Task> act = async () => await alterarHandler.Handle(new AlterarSubgrupoApoliceCommand
        {
            Codigo = "10",
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId,
            ApolicePublicId = apolice.PublicId,
            SubgrupoPublicId = publicId,
            Nome = "   "
        }, CancellationToken.None);

        await act.Should().ThrowAsync<ValidacaoException>()
            .WithMessage("*nome*obrigatório*");
    }

    // ── Inativação ────────────────────────────────────────────────────────

    [Fact]
    public async Task InativarSubgrupo_Ativo_DeveInativar()
    {
        var apolice = CriarApolice("Apólice Inativar Sub");
        _fixture.DbContext.Apolices.Add(apolice);
        await _fixture.DbContext.SaveChangesAsync();

        var criarHandler = new CriarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);
        var publicId = await criarHandler.Handle(new CriarSubgrupoApoliceCommand
        {
            Codigo = "11",
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId,
            ApolicePublicId = apolice.PublicId,
            Nome = "Diretoria"
        }, CancellationToken.None);

        var inativarHandler = new InativarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);
        await inativarHandler.Handle(new InativarSubgrupoApoliceCommand
        {
            ApolicePublicId = apolice.PublicId,
            SubgrupoPublicId = publicId
        }, CancellationToken.None);

        var subgrupo = await _fixture.DbContext.ApoliceSubgrupos
            .FirstOrDefaultAsync(s => s.PublicId == publicId);

        subgrupo!.Ativo.Should().BeFalse();
    }

    [Fact]
    public async Task InativarSubgrupo_JaInativo_DeveLancarValidacaoException()
    {
        var apolice = CriarApolice("Apólice Inativar Já Inativo");
        _fixture.DbContext.Apolices.Add(apolice);
        await _fixture.DbContext.SaveChangesAsync();

        var criarHandler = new CriarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);
        var publicId = await criarHandler.Handle(new CriarSubgrupoApoliceCommand
        {
            Codigo = "12",
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId,
            ApolicePublicId = apolice.PublicId,
            Nome = "Grupo A"
        }, CancellationToken.None);

        var inativarHandler = new InativarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);

        // Primeira inativação — OK
        await inativarHandler.Handle(new InativarSubgrupoApoliceCommand
        {
            ApolicePublicId = apolice.PublicId,
            SubgrupoPublicId = publicId
        }, CancellationToken.None);

        // Segunda inativação — deve falhar
        Func<Task> act = async () => await inativarHandler.Handle(new InativarSubgrupoApoliceCommand
        {
            ApolicePublicId = apolice.PublicId,
            SubgrupoPublicId = publicId
        }, CancellationToken.None);

        await act.Should().ThrowAsync<ValidacaoException>()
            .WithMessage("*já está inativo*");
    }

    [Theory]
    [InlineData("123456789012345678901234567890", "Matriz (123456789012345678901234567890)")]
    [InlineData(null, "Matriz")]
    public async Task SubgrupoExibicao_ListaEDetalhePreservamNomeECodigoBrutos(string? codigo, string esperado)
    {
        var apolice = CriarApolice();
        var subgrupo = new ApoliceSubgrupoModel
        {
            PublicId = Guid.NewGuid(), Apolice = apolice, Nome = "Matriz", Codigo = codigo, Ativo = true
        };
        _fixture.DbContext.Add(subgrupo);
        await _fixture.DbContext.SaveChangesAsync();
        _fixture.DbContext.ChangeTracker.Clear();

        var queries = new ApolicesQueries(_fixture.DbContext, _fixture.ConveniosConsulta);
        var lista = await new ListarApoliceSubgruposHandler(queries).Handle(
            new ListarApoliceSubgruposQuery(apolice.PublicId), CancellationToken.None);
        var detalhe = await new ObterApoliceSubgrupoHandler(queries).Handle(
            new ObterApoliceSubgrupoPorPublicIdQuery(apolice.PublicId, subgrupo.PublicId), CancellationToken.None);
        Assert.NotNull(detalhe);
        var item = Assert.Single(lista);
        Assert.Equal(subgrupo.PublicId, item.SubgrupoPublicId);
        Assert.Equal(subgrupo.PublicId, detalhe.SubgrupoPublicId);
        foreach (var resposta in new[] { item, detalhe })
        {
            var json = SubgrupoExibicaoJsonAssert.Serializar(resposta);
            SubgrupoExibicaoJsonAssert.Texto(json, "nome", "Matriz");
            SubgrupoExibicaoJsonAssert.Texto(json, "codigo", codigo);
            SubgrupoExibicaoJsonAssert.Texto(json, "nomeExibicao", esperado);
        }
        var persistido = await _fixture.DbContext.ApoliceSubgrupos.AsNoTracking().SingleAsync(s => s.PublicId == subgrupo.PublicId);
        Assert.Equal("Matriz", persistido.Nome);
        Assert.Equal(codigo, persistido.Codigo);
    }

    // ── Queries ───────────────────────────────────────────────────────────

    [Fact]
    public async Task ListarSubgrupos_DeveRetornarSomenteSubgruposDaApolice()
    {
        var apoliceA = CriarApolice("Apólice A Listar");
        var apoliceB = CriarApolice("Apólice B Listar");
        _fixture.DbContext.Apolices.AddRange(apoliceA, apoliceB);
        await _fixture.DbContext.SaveChangesAsync();

        var criarHandler = new CriarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);

        // Subgrupos da Apólice A
        await criarHandler.Handle(new CriarSubgrupoApoliceCommand { Codigo = "13", ConvenioCobrancaPublicId = _fixture.ConvenioPublicId, ApolicePublicId = apoliceA.PublicId, Nome = "Sub A1" }, CancellationToken.None);
        await criarHandler.Handle(new CriarSubgrupoApoliceCommand { Codigo = "14", ConvenioCobrancaPublicId = _fixture.ConvenioPublicId, ApolicePublicId = apoliceA.PublicId, Nome = "Sub A2" }, CancellationToken.None);

        // Subgrupo da Apólice B — não deve aparecer na listagem de A
        await criarHandler.Handle(new CriarSubgrupoApoliceCommand { Codigo = "15", ConvenioCobrancaPublicId = _fixture.ConvenioPublicId, ApolicePublicId = apoliceB.PublicId, Nome = "Sub B1" }, CancellationToken.None);

        var queries = new ApolicesQueries(_fixture.DbContext, _fixture.ConveniosConsulta);
        var handler = new ListarApoliceSubgruposHandler(queries);

        var result = await handler.Handle(new ListarApoliceSubgruposQuery(apoliceA.PublicId), CancellationToken.None);

        result.Should().HaveCount(2);
        result.Select(s => s.Nome).Should().BeEquivalentTo(["Sub a1", "Sub a2"]);
        result.All(s => s.Ativo).Should().BeTrue();
    }

    [Fact]
    public async Task ObterSubgrupo_PublicIdCorreto_DeveRetornar()
    {
        var apolice = CriarApolice("Apólice Obter Sub");
        _fixture.DbContext.Apolices.Add(apolice);
        await _fixture.DbContext.SaveChangesAsync();

        var criarHandler = new CriarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);
        var publicId = await criarHandler.Handle(new CriarSubgrupoApoliceCommand
        {
            Codigo = "16",
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId,
            ApolicePublicId = apolice.PublicId,
            Nome = "Folha"
        }, CancellationToken.None);

        var queries = new ApolicesQueries(_fixture.DbContext, _fixture.ConveniosConsulta);
        var handler = new ObterApoliceSubgrupoHandler(queries);

        var result = await handler.Handle(
            new ObterApoliceSubgrupoPorPublicIdQuery(apolice.PublicId, publicId),
            CancellationToken.None);

        result.Should().NotBeNull();
        result!.SubgrupoPublicId.Should().Be(publicId);
        result.Nome.Should().Be("Folha");
        result.Ativo.Should().BeTrue();
    }

    [Fact]
    public async Task ObterSubgrupo_PublicIdDeOutraApolice_DeveRetornarNull()
    {
        var apoliceA = CriarApolice("Apólice A Obter Isolamento");
        var apoliceB = CriarApolice("Apólice B Obter Isolamento");
        _fixture.DbContext.Apolices.AddRange(apoliceA, apoliceB);
        await _fixture.DbContext.SaveChangesAsync();

        var criarHandler = new CriarSubgrupoApoliceHandler(_fixture.SubgruposCadastro);
        var publicIdSubA = await criarHandler.Handle(new CriarSubgrupoApoliceCommand
        {
            Codigo = "17",
            ConvenioCobrancaPublicId = _fixture.ConvenioPublicId,
            ApolicePublicId = apoliceA.PublicId,
            Nome = "Sub da A"
        }, CancellationToken.None);

        // Tenta obter Sub da A usando contexto da Apólice B
        var queries = new ApolicesQueries(_fixture.DbContext, _fixture.ConveniosConsulta);
        var handler = new ObterApoliceSubgrupoHandler(queries);

        var result = await handler.Handle(
            new ObterApoliceSubgrupoPorPublicIdQuery(apoliceB.PublicId, publicIdSubA),
            CancellationToken.None);

        result.Should().BeNull(); // isolamento correto
    }
}
