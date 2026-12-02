using WebApolice.SharedKernel.Application.Exceptions;

namespace WebApolice.Modulos.Seguro.Application.UseCases.Apolices;

public static class CodigoSubgrupo
{
    public static string Normalizar(string? codigo)
    {
        if (string.IsNullOrEmpty(codigo) || codigo.Length > 30 || codigo.Any(c => c is < '0' or > '9'))
            throw new ValidacaoException("O Código do Subgrupo é obrigatório e deve conter apenas números, com até 30 dígitos.");

        var normalizado = codigo.TrimStart('0');
        return normalizado.Length == 0 ? "0" : normalizado;
    }
}
