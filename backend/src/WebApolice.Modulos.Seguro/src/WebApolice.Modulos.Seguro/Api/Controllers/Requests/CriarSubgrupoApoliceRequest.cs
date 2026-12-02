namespace WebApolice.Modulos.Seguro.Api.Controllers.Requests;

/// <summary>
/// Payload para criação de um Subgrupo da Apólice.
/// Nome, código numérico e Convênio de Cobrança são obrigatórios.
/// </summary>
public class CriarSubgrupoApoliceRequest
{
    public string Codigo { get; set; } = null!;

    /// <summary>
    /// Nome do Subgrupo. O sistema não interpreta o valor — é apenas uma identificação funcional.
    /// Exemplos: "Matriz", "Filial Centro", "Funcionários", "Débito em Conta".
    /// </summary>
    public string Nome { get; set; } = null!;

    public string? Observacao { get; set; }
    public Guid? ConvenioCobrancaPublicId { get; set; }
}
