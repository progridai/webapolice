using System;

namespace WebApolice.Modulos.Seguro.Application.UseCases.Apolices.CriarSubgrupo;

/// <summary>
/// Command para criar um novo Subgrupo da Apólice.
/// Exige nome, código numérico e Convênio de Cobrança; observação é opcional.
/// O Subgrupo pertence exclusivamente à Apólice indicada.
/// </summary>
public class CriarSubgrupoApoliceCommand
{
    public Guid ApolicePublicId { get; set; }

    public string Codigo { get; set; } = null!;

    /// <summary>
    /// Nome do Subgrupo. Identificação funcional — o sistema não interpreta o valor.
    /// Exemplos: "Matriz", "Filial Centro", "Funcionários".
    /// </summary>
    public string Nome { get; set; } = null!;

    public string? Observacao { get; set; }
    public Guid? ConvenioCobrancaPublicId { get; set; }
}
