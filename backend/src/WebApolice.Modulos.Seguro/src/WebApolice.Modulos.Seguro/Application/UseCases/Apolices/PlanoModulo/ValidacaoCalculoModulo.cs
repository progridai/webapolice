using WebApolice.Modulos.Seguro.Application.Ports;
using WebApolice.SharedKernel.Application.Exceptions;

namespace WebApolice.Modulos.Seguro.Application.UseCases.Apolices.PlanoModulo;

public static class ValidacaoCalculoModulo
{
    private const decimal LimiteMonetario = 9999999999999999.99m;

    public static void Validar(CalculoModuloDados dados)
    {
        if (dados.Revisao < 0 || dados.TipoTaxa is not ("GLOBAL" or "COBERTURA"))
            throw new ValidacaoException("Selecione taxa global do pacote ou taxa por Cobertura.");
        if (dados.Coberturas is null || dados.Coberturas.Count is < 1 or > 200 || dados.Coberturas.Any(c => c is null))
            throw new ValidacaoException("Configure de 1 a 200 Coberturas ativas.");
        if (dados.Coberturas.Any(c => c.VinculoPublicId == Guid.Empty) || dados.Coberturas.Select(c => c.VinculoPublicId).Distinct().Count() != dados.Coberturas.Count)
            throw new ValidacaoException("Os vínculos das Coberturas devem ser válidos e únicos.");
        if (dados.Coberturas.Count(c => c.Basica) != 1)
            throw new ValidacaoException("O Módulo deve possuir exatamente uma Cobertura básica ativa.");
        foreach (var c in dados.Coberturas)
        {
            if (c.Faixas is null || c.Capitais is null || c.Capitais.Any(v => v is null))
                throw new ValidacaoException("Informe as listas de faixas e opções de capital.");
            if (c.SorteiosMes is < 1)
                throw new ValidacaoException("A quantidade de sorteios por mês deve ser um inteiro positivo.");
            if (c.Basica)
            {
                if (c.TipoCapital != "BASICA") throw new ValidacaoException("A básica deve definir o intervalo de capital.");
                ValidarDinheiro(c.CapitalMinimo); ValidarDinheiro(c.CapitalMaximo); ValidarDinheiro(c.PassoCapital);
                if (c.CapitalMinimo > c.CapitalMaximo || (c.CapitalMaximo - c.CapitalMinimo) % c.PassoCapital != 0)
                    throw new ValidacaoException("O máximo deve ser maior ou igual ao mínimo e respeitar o passo de capital.");
                if (c.PercentualBasica.HasValue || c.CapitalFixo.HasValue) throw new ValidacaoException("A básica não usa percentual ou capital fixo.");
                if (c.Capitais.Count > 1000 || c.Capitais.Select(v => v.Valor).Distinct().Count() != c.Capitais.Count)
                    throw new ValidacaoException("Informe até 1.000 opções de capital sem repetições.");
                foreach (var capital in c.Capitais)
                {
                    ValidarDinheiro(capital.Valor);
                    if (capital.Valor < c.CapitalMinimo || capital.Valor > c.CapitalMaximo || (capital.Valor - c.CapitalMinimo) % c.PassoCapital != 0)
                        throw new ValidacaoException("Cada opção de capital deve estar no intervalo e respeitar o passo da básica.");
                }
            }
            else
            {
                if (c.CapitalMinimo.HasValue || c.CapitalMaximo.HasValue || c.PassoCapital.HasValue || c.Capitais.Count != 0)
                    throw new ValidacaoException("Somente a básica define intervalo e opções de capital.");
                if (c.TipoCapital == "PERCENTUAL")
                {
                    if (c.PercentualBasica is null or <= 0 or > 99999.9999m || decimal.Round(c.PercentualBasica.Value, 4) != c.PercentualBasica || c.CapitalFixo.HasValue)
                        throw new ValidacaoException("Informe o percentual positivo da básica com até quatro casas, sem capital fixo.");
                }
                else if (c.TipoCapital == "FIXO")
                {
                    ValidarDinheiro(c.CapitalFixo);
                    if (c.PercentualBasica.HasValue) throw new ValidacaoException("Capital fixo não usa percentual da básica.");
                }
                else throw new ValidacaoException("Selecione percentual da básica ou capital próprio fixo.");
            }
            var exigeFaixas = dados.TipoTaxa == "COBERTURA" || c.Basica;
            if (!exigeFaixas && c.Faixas.Count != 0)
                throw new ValidacaoException("Na taxa global, somente a básica recebe as faixas do pacote.");
            ValidarFaixas(c.Faixas, exigeFaixas);
        }
    }

    public static void ValidarFaixas(IReadOnlyList<FaixaEtariaDados> faixas, bool obrigatorias = true)
    {
        if (faixas.Count > 121 || (obrigatorias && faixas.Count == 0) || faixas.Any(f => f is null))
            throw new ValidacaoException("Informe de 1 a 121 faixas etárias para cada tabela de taxas.");
        var anterior = -1;
        foreach (var f in faixas.OrderBy(f => f.IdadeDe))
        {
            if (f.IdadeDe < 0 || f.IdadeAte > 120 || f.IdadeDe > f.IdadeAte || f.IdadeDe <= anterior)
                throw new ValidacaoException("As idades devem estar entre 0 e 120, com início menor ou igual ao fim e sem sobreposição.");
            if (f.TaxaPorMil < 0 || f.TaxaPorMil > 9999999999.99999999m || decimal.Round(f.TaxaPorMil, 8) != f.TaxaPorMil)
                throw new ValidacaoException("A taxa por mil deve ser não negativa e ter até oito casas decimais.");
            anterior = f.IdadeAte;
        }
    }

    private static void ValidarDinheiro(decimal? valor)
    {
        if (valor is null or <= 0 || valor > LimiteMonetario || decimal.Round(valor.Value, 2) != valor)
            throw new ValidacaoException("Capitais e passo devem ser positivos, com até duas casas decimais e dentro do limite monetário.");
    }
}
