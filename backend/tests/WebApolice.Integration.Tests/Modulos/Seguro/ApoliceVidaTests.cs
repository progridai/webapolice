using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WebApolice.Integration.Tests.Setup;
using WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.CriarApoliceVida;
using WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.AlterarApoliceVida;
using WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.InativarApoliceVida;
using WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ListarVidas;
using WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ObterApoliceVida;
using WebApolice.Modulos.Seguro.Application.Ports;
using WebApolice.Modulos.Seguro.Domain.Modelos;
using WebApolice.Modulos.Seguro.Infrastructure.Persistence.Queries;
using WebApolice.SharedKernel.Application.Exceptions;
using Xunit;

namespace WebApolice.Integration.Tests.Modulos.Seguro;

[Collection("SeguroTests")]
public class ApoliceVidaTests : IClassFixture<SeguroIntegrationTestFixture>
{
    private readonly SeguroIntegrationTestFixture _fixture;

    public ApoliceVidaTests(SeguroIntegrationTestFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<(Guid apolicePublicId, Guid clientePublicId, Guid apoliceSubgrupoPublicId, Guid apoliceModuloPublicId, Guid vinculoPublicId)> SeedDataAsync()
    {
        var apolicePublicId = Guid.NewGuid();
        var clientePublicId = Guid.NewGuid();
        var subgrupoPublicId = Guid.NewGuid();
        var moduloPublicId = Guid.NewGuid();

        var apolice = new ApoliceModel
        {
            PublicId = apolicePublicId,
            EstipulanteId = 1,
            SeguradoraId = 1,
            Nome = "Apólice Teste Vidas",
            DataInicioVigencia = new DateOnly(2025, 1, 1),
            Status = "Vigente",
            Ativo = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
        _fixture.DbContext.Apolices.Add(apolice);
        await _fixture.DbContext.SaveChangesAsync();

        var pessoa = new WebApolice.Modulos.Cadastro.Domain.Clientes.PessoaModel(1, "Cliente Teste Vida", "52998224725", "52998224725", true, null, null, null);
        _fixture.Cadastro.Pessoas.Add(pessoa);
        await _fixture.Cadastro.SaveChangesAsync();
        var cliente = new WebApolice.Modulos.Cadastro.Domain.Cliente(pessoa.Id, 1);
        typeof(WebApolice.Modulos.Cadastro.Domain.Cliente).GetProperty("PublicId")!.SetValue(cliente, clientePublicId);
        _fixture.Cadastro.Clientes.Add(cliente);
        var modulo = new WebApolice.Modulos.Cadastro.Domain.Modelos.ModuloModel { PublicId = Guid.NewGuid(), Nome = "Módulo Teste Vida", Ativo = true, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow };
        _fixture.Cadastro.Modulos.Add(modulo);
        await _fixture.Cadastro.SaveChangesAsync();

        var apoliceSubgrupo = new ApoliceSubgrupoModel
        {
            ApoliceId = apolice.Id,
            PublicId = subgrupoPublicId,
            Nome = "Subgrupo Teste Vida",
            Ativo = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _fixture.DbContext.ApoliceSubgrupos.Add(apoliceSubgrupo);

        var apoliceModulo = new ApoliceModuloModel
        {
            ApoliceId = apolice.Id,
            ModuloId = modulo.Id,
            PublicId = moduloPublicId,
            DataInicio = new DateOnly(2025, 1, 1),
            DataFim = new DateOnly(2025, 12, 31),
            Ativo = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _fixture.DbContext.ApoliceModulos.Add(apoliceModulo);

        await _fixture.DbContext.SaveChangesAsync();

        if (!await _fixture.Cadastro.Estipulantes.AnyAsync(e => e.Id == 1))
        {
            _fixture.Cadastro.Estipulantes.Add(new() { Id = 1, PublicId = Guid.NewGuid(), Nome = "Estipulante Vidas", Ativo = true });
            await _fixture.Cadastro.SaveChangesAsync();
        }
        var vinculo = new WebApolice.Modulos.Cadastro.Domain.Modelos.ClienteVinculoModel(cliente.Id, pessoa.Id, 1, "MAT-Vida");
        _fixture.Cadastro.Vinculos.Add(vinculo); await _fixture.Cadastro.SaveChangesAsync();
        return (apolicePublicId, clientePublicId, subgrupoPublicId, moduloPublicId, vinculo.PublicId);
    }

    [Theory]
    [InlineData(true, "123456789012345678901234567890", "Subgrupo Teste Vida (123456789012345678901234567890)")]
    [InlineData(true, null, "Subgrupo Teste Vida")]
    [InlineData(false, null, null)]
    public async Task SubgrupoExibicao_VidaListaEDetalheUsamVinculoAtual(bool vinculado, string? codigo, string? esperado)
    {
        var data = await SeedDataAsync();
        var subgrupo = await _fixture.DbContext.ApoliceSubgrupos.SingleAsync(s => s.PublicId == data.apoliceSubgrupoPublicId);
        subgrupo.Codigo = codigo;
        await _fixture.DbContext.SaveChangesAsync();
        var criar = new CriarApoliceVidaHandler(
            new WebApolice.Modulos.Seguro.Infrastructure.Persistence.Repositories.ApoliceVinculosRepository(_fixture.DbContext),
            SeguroPersistenciaTestes.ConsultasCadastro(_fixture.DbContext), _fixture.OperacaoVidas, _fixture.VinculosVida);
        var vidaId = await criar.Handle(new CriarApoliceVidaCommand
        {
            ApolicePublicId = data.apolicePublicId, ClientePublicId = data.clientePublicId,
            ClienteVinculoPublicId = data.vinculoPublicId,
            ApoliceSubgrupoPublicId = vinculado ? data.apoliceSubgrupoPublicId : null,
            UsuarioPublicId = Guid.NewGuid()
        }, CancellationToken.None);
        _fixture.DbContext.ChangeTracker.Clear();
        var queries = new ApolicesQueries(_fixture.DbContext, cadastro: SeguroPersistenciaTestes.ConsultasCadastro(_fixture.DbContext));
        var lista = await queries.ListarVidasPaginadoAsync(data.apolicePublicId, 1, 50, null, null, null, null, null, CancellationToken.None);
        var detalhe = await queries.ObterApoliceVidaPorPublicIdAsync(data.apolicePublicId, vidaId, CancellationToken.None);
        Assert.NotNull(detalhe);
        var item = Assert.Single(lista.Items);
        Assert.Equal(vidaId, item.ApoliceVidaPublicId);
        Assert.Equal(vidaId, detalhe.ApoliceVidaPublicId);
        foreach (var resposta in new[] { item, detalhe })
        {
            var json = SubgrupoExibicaoJsonAssert.Serializar(resposta);
            SubgrupoExibicaoJsonAssert.Texto(json, "subgrupoNome", vinculado ? "Subgrupo Teste Vida" : null);
            SubgrupoExibicaoJsonAssert.Texto(json, "subgrupoCodigo", vinculado ? codigo : null);
            SubgrupoExibicaoJsonAssert.Texto(json, "subgrupoExibicao", esperado);
        }
    }

    [Fact]
    public async Task CriarVida_CombinacoesValidas()
    {
        var data = await SeedDataAsync();
        var handler = new CriarApoliceVidaHandler(new WebApolice.Modulos.Seguro.Infrastructure.Persistence.Repositories.ApoliceVinculosRepository(_fixture.DbContext), WebApolice.Integration.Tests.Setup.SeguroPersistenciaTestes.ConsultasCadastro(_fixture.DbContext), _fixture.OperacaoVidas, _fixture.VinculosVida);

        // Direto
        var vidaDiretaId = await handler.Handle(new CriarApoliceVidaCommand
        {
            ApolicePublicId = data.apolicePublicId,
            ClientePublicId = data.clientePublicId,
            ClienteVinculoPublicId = data.vinculoPublicId,
            DataInicioVigencia = new DateOnly(2025, 2, 1),
            UsuarioPublicId = Guid.NewGuid()
        }, CancellationToken.None);
        vidaDiretaId.Should().NotBeEmpty();

        // Subgrupo
        var vidaSubId = await handler.Handle(new CriarApoliceVidaCommand
        {
            ApolicePublicId = data.apolicePublicId,
            ClientePublicId = data.clientePublicId,
            ClienteVinculoPublicId = data.vinculoPublicId,
            ApoliceSubgrupoPublicId = data.apoliceSubgrupoPublicId,
            UsuarioPublicId = Guid.NewGuid()
        }, CancellationToken.None);
        vidaSubId.Should().NotBeEmpty();

        // Módulo
        var vidaModId = await handler.Handle(new CriarApoliceVidaCommand
        {
            ApolicePublicId = data.apolicePublicId,
            ClientePublicId = data.clientePublicId,
            ClienteVinculoPublicId = data.vinculoPublicId,
            ApoliceModuloPublicId = data.apoliceModuloPublicId,
            UsuarioPublicId = Guid.NewGuid()
        }, CancellationToken.None);
        vidaModId.Should().NotBeEmpty();

        // Subgrupo + Módulo
        var vidaSubModId = await handler.Handle(new CriarApoliceVidaCommand
        {
            ApolicePublicId = data.apolicePublicId,
            ClientePublicId = data.clientePublicId,
            ClienteVinculoPublicId = data.vinculoPublicId,
            ApoliceSubgrupoPublicId = data.apoliceSubgrupoPublicId,
            ApoliceModuloPublicId = data.apoliceModuloPublicId,
            UsuarioPublicId = Guid.NewGuid()
        }, CancellationToken.None);
        vidaSubModId.Should().NotBeEmpty();

        // Queries
        IApolicesQueries queries = new ApolicesQueries(_fixture.DbContext, cadastro: SeguroPersistenciaTestes.ConsultasCadastro(_fixture.DbContext));

        var list = await queries.ListarVidasPaginadoAsync(data.apolicePublicId, 1, 50, null, null, null, null, null, CancellationToken.None);
        list.TotalCount.Should().BeGreaterThanOrEqualTo(4);

        var vDireto = await queries.ObterApoliceVidaPorPublicIdAsync(data.apolicePublicId, vidaDiretaId, CancellationToken.None);
        vDireto.Should().NotBeNull();
        vDireto!.ClienteVinculoPublicId.Should().Be(data.vinculoPublicId);
        vDireto.VinculoMatricula.Should().Be("MAT-Vida");
        vDireto.ApoliceSubgrupoPublicId.Should().BeNull();
        vDireto.ApoliceModuloPublicId.Should().BeNull();

        var vSub = await queries.ObterApoliceVidaPorPublicIdAsync(data.apolicePublicId, vidaSubId, CancellationToken.None);
        vSub!.ApoliceSubgrupoPublicId.Should().Be(data.apoliceSubgrupoPublicId);
        vSub.ApoliceModuloPublicId.Should().BeNull();

        var vMod = await queries.ObterApoliceVidaPorPublicIdAsync(data.apolicePublicId, vidaModId, CancellationToken.None);
        vMod!.ApoliceSubgrupoPublicId.Should().BeNull();
        vMod.ApoliceModuloPublicId.Should().Be(data.apoliceModuloPublicId);

        var vSubMod = await queries.ObterApoliceVidaPorPublicIdAsync(data.apolicePublicId, vidaSubModId, CancellationToken.None);
        vSubMod!.ApoliceSubgrupoPublicId.Should().Be(data.apoliceSubgrupoPublicId);
        vSubMod.ApoliceModuloPublicId.Should().Be(data.apoliceModuloPublicId);
    }

    [Fact]
    public async Task CriarVida_SubgrupoOuModuloDeOutraApolice_RetornaErro()
    {
        var data = await SeedDataAsync();
        var handler = new CriarApoliceVidaHandler(new WebApolice.Modulos.Seguro.Infrastructure.Persistence.Repositories.ApoliceVinculosRepository(_fixture.DbContext), WebApolice.Integration.Tests.Setup.SeguroPersistenciaTestes.ConsultasCadastro(_fixture.DbContext), _fixture.OperacaoVidas, _fixture.VinculosVida);

        var outraApolice = new ApoliceModel
        {
            PublicId = Guid.NewGuid(),
            EstipulanteId = 1,
            SeguradoraId = 1,
            Nome = "Outra Apólice",
            DataInicioVigencia = new DateOnly(2025, 1, 1),
            Ativo = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
        _fixture.DbContext.Apolices.Add(outraApolice);
        await _fixture.DbContext.SaveChangesAsync();

        var outroSubgrupo = new ApoliceSubgrupoModel
        {
            ApoliceId = outraApolice.Id,
            PublicId = Guid.NewGuid(),
            Nome = "Outro",
            Ativo = true
        };
        _fixture.DbContext.ApoliceSubgrupos.Add(outroSubgrupo);
        await _fixture.DbContext.SaveChangesAsync();

        var act1 = async () => await handler.Handle(new CriarApoliceVidaCommand
        {
            ApolicePublicId = data.apolicePublicId,
            ClientePublicId = data.clientePublicId,
            ClienteVinculoPublicId = data.vinculoPublicId,
            ApoliceSubgrupoPublicId = outroSubgrupo.PublicId,
            UsuarioPublicId = Guid.NewGuid()
        }, CancellationToken.None);

        await act1.Should().ThrowAsync<ValidacaoException>().WithMessage("*pertence a outra Apólice*");
    }

    [Fact]
    public async Task CriarVida_ForaDaVigenciaDaApolice_RetornaErro()
    {
        var data = await SeedDataAsync();
        var handler = new CriarApoliceVidaHandler(new WebApolice.Modulos.Seguro.Infrastructure.Persistence.Repositories.ApoliceVinculosRepository(_fixture.DbContext), WebApolice.Integration.Tests.Setup.SeguroPersistenciaTestes.ConsultasCadastro(_fixture.DbContext), _fixture.OperacaoVidas, _fixture.VinculosVida);

        var act = async () => await handler.Handle(new CriarApoliceVidaCommand
        {
            ApolicePublicId = data.apolicePublicId,
            ClientePublicId = data.clientePublicId,
            ClienteVinculoPublicId = data.vinculoPublicId,
            DataInicioVigencia = new DateOnly(2024, 12, 31), // Apólice inicia em 01/01/2025
            UsuarioPublicId = Guid.NewGuid()
        }, CancellationToken.None);

        await act.Should().ThrowAsync<ValidacaoException>().WithMessage("*não pode ser anterior à data de início de Apólice*");
    }

    [Fact]
    public async Task AlterarEInativarVida_FluxoCompleto()
    {
        var data = await SeedDataAsync();
        var criarHandler = new CriarApoliceVidaHandler(new WebApolice.Modulos.Seguro.Infrastructure.Persistence.Repositories.ApoliceVinculosRepository(_fixture.DbContext), WebApolice.Integration.Tests.Setup.SeguroPersistenciaTestes.ConsultasCadastro(_fixture.DbContext), _fixture.OperacaoVidas, _fixture.VinculosVida);

        var vidaId = await criarHandler.Handle(new CriarApoliceVidaCommand
        {
            ApolicePublicId = data.apolicePublicId,
            ClientePublicId = data.clientePublicId,
            ClienteVinculoPublicId = data.vinculoPublicId,
            UsuarioPublicId = Guid.NewGuid()
        }, CancellationToken.None);

        var alterarHandler = new AlterarApoliceVidaHandler(new WebApolice.Modulos.Seguro.Infrastructure.Persistence.Repositories.ApoliceVinculosRepository(_fixture.DbContext), SeguroPersistenciaTestes.ConsultasCadastro(_fixture.DbContext), _fixture.OperacaoVidas, _fixture.VinculosVida);
        await alterarHandler.Handle(new AlterarApoliceVidaCommand
        {
            ApolicePublicId = data.apolicePublicId,
            ApoliceVidaPublicId = vidaId,
            ApoliceSubgrupoPublicId = data.apoliceSubgrupoPublicId, // Adiciona subgrupo
            ApoliceModuloPublicId = data.apoliceModuloPublicId,     // Adiciona modulo
            DataInicioVigencia = new DateOnly(2025, 3, 1),
            Observacao = "Atualizado",
            UsuarioPublicId = Guid.NewGuid()
        }, CancellationToken.None);

        IApolicesQueries queries = new ApolicesQueries(_fixture.DbContext, cadastro: SeguroPersistenciaTestes.ConsultasCadastro(_fixture.DbContext));
        var vidaAtualizada = await queries.ObterApoliceVidaPorPublicIdAsync(data.apolicePublicId, vidaId, CancellationToken.None);
        vidaAtualizada!.DataInicioVigencia.Should().Be(new DateOnly(2025, 3, 1));
        vidaAtualizada.Observacao.Should().Be("Atualizado");
        vidaAtualizada.ApoliceSubgrupoPublicId.Should().Be(data.apoliceSubgrupoPublicId);
        vidaAtualizada.ApoliceModuloPublicId.Should().Be(data.apoliceModuloPublicId);

        // Remover Subgrupo
        await alterarHandler.Handle(new AlterarApoliceVidaCommand
        {
            ApolicePublicId = data.apolicePublicId,
            ApoliceVidaPublicId = vidaId,
            ApoliceSubgrupoPublicId = null, // Remove subgrupo
            ApoliceModuloPublicId = data.apoliceModuloPublicId,
            UsuarioPublicId = Guid.NewGuid()
        }, CancellationToken.None);
        var vidaAtualizada2 = await queries.ObterApoliceVidaPorPublicIdAsync(data.apolicePublicId, vidaId, CancellationToken.None);
        vidaAtualizada2!.ApoliceSubgrupoPublicId.Should().BeNull();
        vidaAtualizada2.ApoliceModuloPublicId.Should().Be(data.apoliceModuloPublicId);

        var inativarHandler = new InativarApoliceVidaHandler(new WebApolice.Modulos.Seguro.Infrastructure.Persistence.Repositories.ApoliceVinculosRepository(_fixture.DbContext));
        await inativarHandler.Handle(new InativarApoliceVidaCommand
        {
            ApolicePublicId = data.apolicePublicId,
            ApoliceVidaPublicId = vidaId,
            UsuarioPublicId = Guid.NewGuid()
        }, CancellationToken.None);

        var vidaInativada = await queries.ObterApoliceVidaPorPublicIdAsync(data.apolicePublicId, vidaId, CancellationToken.None);
        vidaInativada!.Ativo.Should().BeFalse();
        vidaInativada.Status.Should().Be("encerrada");

        // Idempotência
        var act = async () => await inativarHandler.Handle(new InativarApoliceVidaCommand
        {
            ApolicePublicId = data.apolicePublicId,
            ApoliceVidaPublicId = vidaId,
            UsuarioPublicId = Guid.NewGuid()
        }, CancellationToken.None);
        await act.Should().ThrowAsync<ValidacaoException>().WithMessage("*já está encerrada*");
    }
}
