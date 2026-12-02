namespace WebApolice.Modulos.Seguro.Domain.Modelos;

public sealed class ApoliceModuloPlanoModel
{
    public long Id { get; set; }
    public Guid PublicId { get; set; }
    public long ApoliceModuloId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? Ramo { get; set; }
    public bool? Paga { get; set; }
    public bool? Reajuste { get; set; }
    public bool Ativo { get; set; } = true;
    public string? TipoTaxa { get; set; }
    public int RevisaoCalculo { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public ApoliceModuloModel ApoliceModulo { get; set; } = null!;
    public ICollection<ApoliceModuloCoberturaModel> Coberturas { get; set; } = new List<ApoliceModuloCoberturaModel>();
}

public sealed class ApoliceModuloCoberturaModel
{
    public bool BasicaCalculo { get; set; }
    public string? TipoCapital { get; set; }
    public decimal? CapitalMinimo { get; set; }
    public decimal? CapitalMaximo { get; set; }
    public decimal? PassoCapital { get; set; }
    public decimal? PercentualBasica { get; set; }
    public decimal? CapitalFixo { get; set; }
    public int? SorteiosMes { get; set; }
    public ICollection<ModuloCoberturaFaixaModel> Faixas { get; set; } = new List<ModuloCoberturaFaixaModel>();
    public ICollection<ModuloCoberturaCapitalModel> Capitais { get; set; } = new List<ModuloCoberturaCapitalModel>();
    public long Id { get; set; }
    public Guid PublicId { get; set; }
    public long ApoliceModuloPlanoId { get; set; }
    public long CoberturaId { get; set; }
    public Cobertura Cobertura { get; set; } = null!;
    public decimal PremioTitular { get; set; }
    public decimal PremioConjuge { get; set; }
    public bool Ativo { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public ApoliceModuloPlanoModel Plano { get; set; } = null!;
}
