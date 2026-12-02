using System.Text.Json.Serialization;

namespace WebApolice.Modulos.Seguro.Application.Ports;

public sealed class CalculoModuloDados
{
    public int Revisao { get; set; }
    public string? TipoTaxa { get; set; }
    public List<CoberturaCalculoDados> Coberturas { get; set; } = [];
}

public sealed class CoberturaCalculoDados
{
    public Guid VinculoPublicId { get; set; }
    public bool Basica { get; set; }
    public string? TipoCapital { get; set; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public decimal? CapitalMinimo { get; set; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public decimal? CapitalMaximo { get; set; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public decimal? PassoCapital { get; set; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public decimal? PercentualBasica { get; set; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public decimal? CapitalFixo { get; set; }
    public int? SorteiosMes { get; set; }
    public List<FaixaEtariaDados> Faixas { get; set; } = [];
    public List<CapitalOpcaoDados> Capitais { get; set; } = [];
}

public sealed record FaixaEtariaDados([property: JsonRequired] int IdadeDe, [property: JsonRequired] int IdadeAte,
    [property: JsonRequired, JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)] decimal TaxaPorMil);
public sealed record CapitalOpcaoDados(
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)] decimal Valor);
public sealed record ConfiguracaoCalculoModuloDto(CalculoModuloDados Dados, bool Completa);
