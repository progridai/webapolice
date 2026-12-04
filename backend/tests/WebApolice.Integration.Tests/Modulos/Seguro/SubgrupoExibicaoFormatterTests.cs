using System.Text.Json;
using WebApolice.Modulos.Seguro.Application;
using WebApolice.Modulos.Seguro.Application.UseCases.Propostas.RevisarCondicoes;

namespace WebApolice.Integration.Tests.Modulos.Seguro;

public sealed class SubgrupoExibicaoFormatterTests
{
    [Theory]
    [InlineData("Filial", "123456789012345678901234567890", "Filial (123456789012345678901234567890)")]
    [InlineData(" Filial ", " 001 ", "Filial (001)")]
    [InlineData("Filial", null, "Filial")]
    [InlineData("Filial", "", "Filial")]
    [InlineData(" Filial ", " \t ", "Filial")]
    [InlineData(null, "41", null)]
    [InlineData("", "41", null)]
    [InlineData(" \t ", "41", null)]
    [InlineData(null, null, null)]
    public void SubgrupoExibicao_FormataSemConverterCodigoOuInventarNome(string? nome, string? codigo, string? esperado)
    {
        Assert.Equal(esperado, SubgrupoExibicaoFormatter.Formatar(nome, codigo));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SubgrupoExibicao_SerializacaoCanonicaMantemExatamenteContratoAnterior(bool camelCase)
    {
        var condicoes = new CondicoesRegistradas(Guid.NewGuid(), "Módulo", Guid.NewGuid(), "Snapshot",
            new(Guid.NewGuid(), "Plano", "Vida", true, false), []);
        var options = camelCase ? new JsonSerializerOptions(JsonSerializerDefaults.Web) : new JsonSerializerOptions();
        // Mesmo formato e ordem anteriores à adição da propriedade visual, inclusive valores nulos.
        var anterior = JsonSerializer.Serialize(new
        {
            condicoes.ModuloPublicId, condicoes.ModuloNomeRegistrado,
            condicoes.SubgrupoPublicId, condicoes.SubgrupoNomeRegistrado, condicoes.Plano, condicoes.Coberturas
        }, options);
        Assert.Null(condicoes.SubgrupoExibicao);
        Assert.Equal(anterior, JsonSerializer.Serialize(condicoes, options));

        var resposta = condicoes with { SubgrupoExibicao = "Cadastro Atual (41)" };
        var propriedade = camelCase ? "subgrupoExibicao" : "SubgrupoExibicao";
        Assert.Equal("Cadastro Atual (41)", JsonSerializer.SerializeToElement(resposta, options).GetProperty(propriedade).GetString());
        Assert.Null(condicoes.SubgrupoExibicao);
        Assert.Equal(anterior, JsonSerializer.Serialize(condicoes, options));
    }
}
