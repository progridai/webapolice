using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebApolice.Modulos.Seguro.Domain.Modelos;

namespace WebApolice.Modulos.Seguro.Infrastructure.Persistence.Configurations;

public sealed class ApoliceModuloPlanoConfiguration : IEntityTypeConfiguration<ApoliceModuloPlanoModel>
{
    public void Configure(EntityTypeBuilder<ApoliceModuloPlanoModel> b)
    {
        b.ToTable("apolice_modulo_plano", "seguro", t => t.HasCheckConstraint("ck_modulo_plano_nome", "length(btrim(nome)) > 0"));
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).UseIdentityAlwaysColumn();
        b.Property(e => e.PublicId).HasDefaultValueSql("gen_random_uuid()");
        b.HasIndex(e => e.PublicId).IsUnique();
        b.Property(e => e.Nome).HasMaxLength(150).IsRequired();
        b.Property(e => e.Ramo).HasMaxLength(80);
        b.Property(e => e.TipoTaxa).HasMaxLength(20);
        b.Property(e => e.RevisaoCalculo).HasDefaultValue(0);
        b.ToTable(t => t.HasCheckConstraint("ck_modulo_tipo_taxa", "tipo_taxa IS NULL OR tipo_taxa IN ('GLOBAL','COBERTURA')"));
        b.Property(e => e.CreatedAt).HasDefaultValueSql("now()");
        b.Property(e => e.UpdatedAt).HasDefaultValueSql("now()");
        // Um único Plano por vínculo, inclusive quando inativo.
        b.HasIndex(e => e.ApoliceModuloId).IsUnique().HasFilter("deleted_at IS NULL");
        b.HasOne(e => e.ApoliceModulo).WithMany().HasForeignKey(e => e.ApoliceModuloId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(e => e.Coberturas).WithOne(e => e.Plano).HasForeignKey(e => e.ApoliceModuloPlanoId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ApoliceModuloCoberturaConfiguration : IEntityTypeConfiguration<ApoliceModuloCoberturaModel>
{
    public void Configure(EntityTypeBuilder<ApoliceModuloCoberturaModel> b)
    {
        b.ToTable("apolice_modulo_cobertura", "seguro", t =>
        {
            t.HasCheckConstraint("ck_modulo_cobertura_premios", "premio_titular >= 0 AND premio_conjuge >= 0");
        });
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).UseIdentityAlwaysColumn();
        b.Property(e => e.PublicId).HasDefaultValueSql("gen_random_uuid()");
        b.HasIndex(e => e.PublicId).IsUnique();
        b.HasOne(e => e.Cobertura).WithMany().HasForeignKey(e => e.CoberturaId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(e => new { e.ApoliceModuloPlanoId, e.CoberturaId }).IsUnique().HasFilter("deleted_at IS NULL");
        b.Property(e => e.PremioTitular).HasPrecision(18, 2);
        b.Property(e => e.PremioConjuge).HasPrecision(18, 2);
        b.Property(e => e.BasicaCalculo).HasDefaultValue(false);
        b.Property(e => e.TipoCapital).HasMaxLength(20);
        b.Property(e => e.CapitalMinimo).HasPrecision(18, 2);
        b.Property(e => e.CapitalMaximo).HasPrecision(18, 2);
        b.Property(e => e.PassoCapital).HasPrecision(18, 2);
        b.Property(e => e.CapitalFixo).HasPrecision(18, 2);
        b.Property(e => e.PercentualBasica).HasPrecision(9, 4);
        b.HasIndex(e => e.ApoliceModuloPlanoId, "ux_modulo_basica_calculo").IsUnique()
            .HasFilter("basica_calculo AND ativo AND deleted_at IS NULL");
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_modulo_capital_tipo", "tipo_capital IS NULL OR tipo_capital IN ('BASICA','PERCENTUAL','FIXO')");
            t.HasCheckConstraint("ck_modulo_capital_basica", "(NOT basica_calculo OR tipo_capital = 'BASICA') AND (tipo_capital IS DISTINCT FROM 'BASICA' OR basica_calculo)");
            t.HasCheckConstraint("ck_modulo_capital_valores", "(capital_minimo IS NULL OR capital_minimo > 0) AND (capital_maximo IS NULL OR capital_maximo >= capital_minimo) AND (passo_capital IS NULL OR passo_capital > 0) AND (capital_fixo IS NULL OR capital_fixo > 0) AND (percentual_basica IS NULL OR percentual_basica > 0) AND (sorteios_mes IS NULL OR sorteios_mes > 0)");
        });
        b.HasMany(e => e.Faixas).WithOne(e => e.Cobertura).HasForeignKey(e => e.ApoliceModuloCoberturaId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(e => e.Capitais).WithOne(e => e.Cobertura).HasForeignKey(e => e.ApoliceModuloCoberturaId).OnDelete(DeleteBehavior.Cascade);
        b.Property(e => e.CreatedAt).HasDefaultValueSql("now()");
        b.Property(e => e.UpdatedAt).HasDefaultValueSql("now()");
    }
}

public sealed class ModuloCoberturaFaixaConfiguration : IEntityTypeConfiguration<ModuloCoberturaFaixaModel>
{
    public void Configure(EntityTypeBuilder<ModuloCoberturaFaixaModel> b)
    {
        b.ToTable("apolice_modulo_cobertura_faixa", "seguro", t => t.HasCheckConstraint(
            "ck_modulo_faixa", "idade_de >= 0 AND idade_ate <= 120 AND idade_de <= idade_ate AND taxa_por_mil >= 0"));
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).UseIdentityAlwaysColumn();
        b.Property(e => e.TaxaPorMil).HasPrecision(18, 8);
        b.HasIndex(e => new { e.ApoliceModuloCoberturaId, e.IdadeDe }).IsUnique();
    }
}

public sealed class ModuloCoberturaCapitalConfiguration : IEntityTypeConfiguration<ModuloCoberturaCapitalModel>
{
    public void Configure(EntityTypeBuilder<ModuloCoberturaCapitalModel> b)
    {
        b.ToTable("apolice_modulo_cobertura_capital", "seguro", t => t.HasCheckConstraint("ck_modulo_capital_opcao", "valor > 0"));
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).UseIdentityAlwaysColumn();
        b.Property(e => e.Valor).HasPrecision(18, 2);
        b.HasIndex(e => new { e.ApoliceModuloCoberturaId, e.Valor }).IsUnique();
    }
}
