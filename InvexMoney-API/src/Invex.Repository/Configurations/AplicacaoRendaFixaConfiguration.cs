using Invex.Domain.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Invex.Repository.Configurations;

public class AplicacaoRendaFixaConfiguration : IEntityTypeConfiguration<AplicacaoRendaFixa>
{
    public void Configure(EntityTypeBuilder<AplicacaoRendaFixa> builder)
    {
        builder.ToTable("AplicacoesRendaFixa").HasKey(a => a.Id);

        builder.Property(a => a.Id).HasColumnName("Id");
        builder.Property(a => a.UsuarioId).HasColumnName("UsuarioId").IsRequired();
        builder.Property(a => a.NomeTitulo).HasColumnName("NomeTitulo").IsRequired().HasMaxLength(120);
        builder.Property(a => a.TipoAplicacao).HasColumnName("TipoAplicacao").HasConversion<int>().IsRequired();
        builder.Property(a => a.TipoIndexador).HasColumnName("TipoIndexador").HasConversion<int>().IsRequired();
        builder.Property(a => a.TaxaContratada).HasColumnName("TaxaContratada").HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(a => a.ValorAplicado).HasColumnName("ValorAplicado").HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(a => a.DataAplicacao).HasColumnName("DataAplicacao").HasColumnType("date").IsRequired();
        builder.Property(a => a.DataVencimento).HasColumnName("DataVencimento").HasColumnType("date").IsRequired(false);
        builder.Property(a => a.DataResgate).HasColumnName("DataResgate").HasColumnType("date").IsRequired(false);
        builder.Property(a => a.ValorResgatado).HasColumnName("ValorResgatado").HasColumnType("decimal(18,2)").IsRequired(false);
        builder.Property(a => a.DataCriacao).HasColumnName("DataCriacao").IsRequired();

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(a => a.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(a => new { a.UsuarioId, a.DataAplicacao })
            .HasDatabaseName("IX_AplicacoesRendaFixa_Usuario_Data");
    }
}
