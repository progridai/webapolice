using Microsoft.EntityFrameworkCore;
using WebApolice.Modulos.Seguro.Application.Ports;
using WebApolice.Modulos.Seguro.Application.UseCases.Apolices.PlanoModulo;
using WebApolice.Modulos.Seguro.Domain.Modelos;
using WebApolice.SharedKernel.Application.Exceptions;

namespace WebApolice.Modulos.Seguro.Infrastructure.Persistence.Repositories;

public sealed partial class PlanoModuloApoliceRepository
{
    public async Task<ConfiguracaoCalculoModuloDto> ObterCalculoAsync(Guid apolice, Guid modulo, CancellationToken ct)
    {
        await ObterAsync(apolice, modulo, ct);
        var plano = await ConsultaCalculo().AsNoTracking().SingleOrDefaultAsync(p => p.ApoliceModulo.PublicId == modulo && p.DeletedAt == null, ct)
            ?? throw new ValidacaoException("Cadastre o Plano deste Módulo antes de configurar o cálculo.");
        return CalculoDto(plano);
    }

    public Task<ConfiguracaoCalculoModuloDto> SalvarCalculoAsync(Guid apolice, Guid modulo, CalculoModuloDados dados, CancellationToken ct) =>
        auditoria.ExecutarAsync<ConfiguracaoCalculoModuloDto>(db, "seguro", "apolice_modulo_plano", "configurar_calculo", async token =>
        {
            ValidacaoCalculoModulo.Validar(dados);
            var vinculo = await BloquearVinculoAsync(apolice, modulo, token);
            var plano = await ConsultaCalculo().SingleOrDefaultAsync(p => p.ApoliceModuloId == vinculo.Id && p.DeletedAt == null, token)
                ?? throw new ValidacaoException("Plano não encontrado neste Módulo.");
            if (!plano.Ativo) throw new ValidacaoException("Reative o Plano antes de configurar o cálculo.");
            if (plano.RevisaoCalculo != dados.Revisao)
                throw new ValidacaoException("As Coberturas foram alteradas por outra operação. Recarregue a configuração antes de salvar.");
            var ativas = plano.Coberturas.Where(c => c.DeletedAt == null && c.Ativo).ToList();
            if (!ativas.Select(c => c.PublicId).ToHashSet().SetEquals(dados.Coberturas.Select(c => c.VinculoPublicId)))
                throw new ValidacaoException("Configure exatamente as Coberturas ativas atuais deste Módulo. Recarregue a configuração.");
            if (ativas.Any(c => !c.Cobertura.Ativo))
                throw new ValidacaoException("Reative no cadastro as Coberturas utilizadas antes de configurar o cálculo.");
            var antes = SnapshotCalculo(apolice, modulo, plano);
            // Remove a marcação anterior antes de trocar a básica, respeitando o índice único.
            foreach (var c in plano.Coberturas)
            {
                c.BasicaCalculo = false;
                if (c.TipoCapital == "BASICA") c.TipoCapital = null;
                if (c.Ativo) { db.RemoveRange(c.Faixas); db.RemoveRange(c.Capitais); }
            }
            await db.SaveChangesAsync(token);
            foreach (var c in ativas)
            {
                var d = dados.Coberturas.Single(d => d.VinculoPublicId == c.PublicId);
                c.BasicaCalculo = d.Basica; c.TipoCapital = d.TipoCapital;
                c.CapitalMinimo = d.CapitalMinimo; c.CapitalMaximo = d.CapitalMaximo; c.PassoCapital = d.PassoCapital;
                c.PercentualBasica = d.PercentualBasica; c.CapitalFixo = d.CapitalFixo; c.SorteiosMes = d.SorteiosMes;
                c.Faixas = d.Faixas.Select(f => new ModuloCoberturaFaixaModel { IdadeDe = f.IdadeDe, IdadeAte = f.IdadeAte, TaxaPorMil = f.TaxaPorMil }).ToList();
                c.Capitais = d.Capitais.Select(v => new ModuloCoberturaCapitalModel { Valor = v.Valor }).ToList();
                c.UpdatedAt = DateTimeOffset.UtcNow;
            }
            plano.TipoTaxa = dados.TipoTaxa; plano.RevisaoCalculo++; plano.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(token);
            var resultado = CalculoDto(plano);
            return (resultado, plano.PublicId.ToString(), (object?)antes, (object?)SnapshotCalculo(apolice, modulo, plano));
        }, ct);

    private IQueryable<ApoliceModuloPlanoModel> ConsultaCalculo() => db.ApoliceModuloPlanos
        .Include(p => p.Coberturas.Where(c => c.DeletedAt == null)).ThenInclude(c => c.Cobertura)
        .Include(p => p.Coberturas.Where(c => c.DeletedAt == null)).ThenInclude(c => c.Faixas)
        .Include(p => p.Coberturas.Where(c => c.DeletedAt == null)).ThenInclude(c => c.Capitais).AsSplitQuery();

    private static object SnapshotCalculo(Guid apolice, Guid modulo, ApoliceModuloPlanoModel plano) =>
        Snapshot(apolice, modulo, new { Calculo = CalculoDto(plano, true).Dados, Vinculos = plano.Coberturas.Select(c => new { c.PublicId, c.Ativo }).ToList() });

    private static ConfiguracaoCalculoModuloDto CalculoDto(ApoliceModuloPlanoModel plano, bool incluirInativas = false)
    {
        var dados = new CalculoModuloDados
        {
            TipoTaxa = plano.TipoTaxa, Revisao = plano.RevisaoCalculo,
            Coberturas = plano.Coberturas.Where(c => c.DeletedAt == null && (c.Ativo || incluirInativas)).OrderBy(c => c.PublicId).Select(c => new CoberturaCalculoDados
            {
                VinculoPublicId = c.PublicId, Basica = c.BasicaCalculo, TipoCapital = c.TipoCapital,
                CapitalMinimo = c.CapitalMinimo, CapitalMaximo = c.CapitalMaximo, PassoCapital = c.PassoCapital,
                PercentualBasica = c.PercentualBasica, CapitalFixo = c.CapitalFixo, SorteiosMes = c.SorteiosMes,
                Faixas = c.Faixas.OrderBy(f => f.IdadeDe).Select(f => new FaixaEtariaDados(f.IdadeDe, f.IdadeAte, f.TaxaPorMil)).ToList(),
                Capitais = c.Capitais.OrderBy(v => v.Valor).Select(v => new CapitalOpcaoDados(v.Valor)).ToList()
            }).ToList()
        };
        var completa = plano.Ativo && plano.Coberturas.Where(c => c.DeletedAt == null && c.Ativo).All(c => c.Cobertura.Ativo);
        try { ValidacaoCalculoModulo.Validar(dados); }
        catch (ValidacaoException) { completa = false; }
        return new(dados, completa);
    }
}
