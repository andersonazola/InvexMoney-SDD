using Invex.Domain.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Invex.Repository.Configurations;

public class TransacaoRendaVariavelConfiguration : IEntityTypeConfiguration<TransacaoRendaVariavel>
{
    public void Configure(EntityTypeBuilder<TransacaoRendaVariavel> builder)
    {
        builder.ToTable("TransacoesRendaVariavel").HasKey(t => t.Id);

        builder.Property(t => t.Id).HasColumnName("Id");
        builder.Property(t => t.UsuarioId).HasColumnName("UsuarioId").IsRequired();
        builder.Property(t => t.Ticker).HasColumnName("Ticker").IsRequired().HasMaxLength(12);
        builder.Property(t => t.NomeAtivo).HasColumnName("NomeAtivo").IsRequired().HasMaxLength(120);
        builder.Property(t => t.Categoria).HasColumnName("Categoria").HasConversion<int>().IsRequired();
        builder.Property(t => t.TipoOperacao).HasColumnName("TipoOperacao").HasConversion<int>().IsRequired();
        builder.Property(t => t.DataOperacao).HasColumnName("DataOperacao").HasColumnType("date").IsRequired();
        builder.Property(t => t.Quantidade).HasColumnName("Quantidade").HasColumnType("decimal(18,6)").IsRequired();
        builder.Property(t => t.PrecoUnitario).HasColumnName("PrecoUnitario").HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(t => t.DataCriacao).HasColumnName("DataCriacao").IsRequired();

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(t => t.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(t => new { t.UsuarioId, t.Ticker, t.DataOperacao, t.Id })
            .HasDatabaseName("IX_TransacoesRendaVariavel_Usuario_Ticker_Data");
    }
}
