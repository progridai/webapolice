using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace WebApolice.Integration.Tests.Modulos.Seguro;

public partial class PropostasPostgresTests
{
    [Theory]
    [InlineData("MODULO")]
    [InlineData("MANTER")]
    public async Task SubgrupoExibicao_AplicarAposTrocarSomenteCodigoPreservaPayloadCanonicoAuditado(string tratamento)
    {
        var (dados, id, codigo) = await PrepararRevisaoAsync();
        var subgrupo = await fixture.DbContext.ApoliceSubgrupos.SingleAsync(s => s.PublicId == dados.SubgrupoPublicId);
        subgrupo.Codigo = "41";
        await fixture.DbContext.SaveChangesAsync();
        fixture.DbContext.ChangeTracker.Clear();
        var relogio = new RelogioPropostas();
        var comparacao = await Comparador(codigo, relogio).Handle(new(id, dados), default);
        Assert.Equal("Subgrupo da Adesão (41)", comparacao.Atual.SubgrupoExibicao);

        subgrupo = await fixture.DbContext.ApoliceSubgrupos.SingleAsync(s => s.PublicId == dados.SubgrupoPublicId);
        subgrupo.Codigo = "82";
        await fixture.DbContext.SaveChangesAsync();
        fixture.DbContext.ChangeTracker.Clear();
        var registrosAntes = await fixture.Auditoria.RegistrosAuditoria.AsNoTracking()
            .Where(a => a.RecursoId == id.ToString()).Select(a => a.Id).ToListAsync();

        // A comparação anterior continua aplicável: o código é somente visual.
        await Revisor(codigo, relogio).Handle(Aplicacao(id, dados, comparacao, tratamento), default);
        var registro = Assert.Single(await fixture.Auditoria.RegistrosAuditoria.AsNoTracking()
            .Where(a => a.RecursoId == id.ToString() && !registrosAntes.Contains(a.Id)).ToListAsync());
        Assert.NotNull(registro.DadosAnteriores);
        Assert.NotNull(registro.DadosPosteriores);
        var antes = comparacao.Atual with { SubgrupoExibicao = null };
        var destino = (tratamento == "MANTER" ? comparacao.MantendoAjustes : comparacao.Modulo)
            with { SubgrupoExibicao = null };
        Assert.True(System.Text.Json.Nodes.JsonNode.DeepEquals(
            JsonSerializer.SerializeToNode(antes),
            System.Text.Json.Nodes.JsonNode.Parse(registro.DadosAnteriores.RootElement.GetProperty("Condicoes").GetRawText())));
        Assert.True(System.Text.Json.Nodes.JsonNode.DeepEquals(
            JsonSerializer.SerializeToNode(destino),
            System.Text.Json.Nodes.JsonNode.Parse(registro.DadosPosteriores.RootElement.GetProperty("Condicoes").GetRawText())));
    }
}
