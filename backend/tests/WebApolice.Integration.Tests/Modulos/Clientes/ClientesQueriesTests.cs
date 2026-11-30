using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WebApolice.Integration.Tests.Setup;
using WebApolice.Modulos.Cadastro;
using WebApolice.Modulos.Cadastro.Application.Ports;
using WebApolice.Modulos.Cadastro.Domain;
using WebApolice.Modulos.Cadastro.Domain.Clientes;
using WebApolice.Modulos.Cadastro.Infrastructure.Persistence;

namespace WebApolice.Integration.Tests.Modulos.Clientes;

public class ClientesQueriesTests : IClassFixture<ClientesIntegrationTestFixture>
{
    private readonly ClientesIntegrationTestFixture _fixture;

    public ClientesQueriesTests(ClientesIntegrationTestFixture fixture) => _fixture = fixture;

    [Theory]
    [InlineData("OBSERVAÇÃO DO CLIENTE", "Observação do Cliente")]
    [InlineData(null, null)]
    public async Task DetalheRetornaObservacaoPersistidaDoCliente(string? observacao, string? esperada)
    {
        var db = _fixture.DbContext;
        var pessoa = new PessoaModel(1, "Cliente Homologação", null, null, false, null, null,
            "Observação Exclusiva da Pessoa");
        db.Pessoas.Add(pessoa);
        await db.SaveChangesAsync();
        var cliente = new Cliente(pessoa.Id, 1);
        cliente.AtualizarDados(false, null, observacao, null);
        db.Clientes.Add(cliente);
        await db.SaveChangesAsync();
        var publicId = cliente.PublicId;
        db.ChangeTracker.Clear();

        var services = new ServiceCollection();
        services.AddCadastroModule(new ConfigurationBuilder().Build());
        services.AddSingleton<CadastroDbContext>(db);
        await using var provider = services.BuildServiceProvider();
        var result = await provider.GetRequiredService<IClientesQueries>().ObterDetalheAsync(publicId, default);

        Assert.NotNull(result);
        Assert.Equal(esperada, result.Observacao);
        // O nome JSON precisa corresponder ao contrato já consumido na tela e na edição.
        var json = JsonSerializer.SerializeToElement(result, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Equal(esperada, json.GetProperty("observacao").GetString());
    }
}
