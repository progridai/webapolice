namespace WebApolice.Modulos.Seguro.Application;

/// <summary>Compõe apenas a identificação visual, sem normalizar códigos ou alterar snapshots.</summary>
public static class SubgrupoExibicaoFormatter
{
    public static string? Formatar(string? nome, string? codigo)
    {
        if (string.IsNullOrWhiteSpace(nome)) return null;
        return string.IsNullOrWhiteSpace(codigo) ? nome.Trim() : $"{nome.Trim()} ({codigo.Trim()})";
    }
}
