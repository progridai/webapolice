namespace WebApolice.Modulos.Seguro.Domain.Modelos;

public sealed class ModuloCoberturaFaixaModel
{
    public long Id { get; set; }
    public long ApoliceModuloCoberturaId { get; set; }
    public ApoliceModuloCoberturaModel Cobertura { get; set; } = null!;
    public int IdadeDe { get; set; }
    public int IdadeAte { get; set; }
    public decimal TaxaPorMil { get; set; }
}

public sealed class ModuloCoberturaCapitalModel
{
    public long Id { get; set; }
    public long ApoliceModuloCoberturaId { get; set; }
    public ApoliceModuloCoberturaModel Cobertura { get; set; } = null!;
    public decimal Valor { get; set; }
}
