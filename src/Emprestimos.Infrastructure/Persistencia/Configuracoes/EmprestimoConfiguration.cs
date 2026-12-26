using Emprestimos.Domain.Emprestimos;
using Emprestimos.Infrastructure.Identidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Emprestimos.Infrastructure.Persistencia.Configuracoes;

public sealed class EmprestimoConfiguration : IEntityTypeConfiguration<Emprestimo>
{
    public void Configure(EntityTypeBuilder<Emprestimo> builder)
    {
        builder.ToTable("emprestimos", tabela =>
        {
            tabela.HasCheckConstraint(
                "ck_emprestimos_renovacoes", "renovacoes_utilizadas >= 0");
            tabela.HasCheckConstraint(
                "ck_emprestimos_datas",
                "data_prevista_devolucao > data_emprestimo " +
                "AND (data_devolucao IS NULL OR data_devolucao >= data_emprestimo)");
        });

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(e => e.LivroId).HasColumnName("livro_id").IsRequired();
        builder.Property(e => e.LeitorId).HasColumnName("leitor_id")
            .HasMaxLength(450).IsRequired();
        builder.Property(e => e.DataEmprestimo).HasColumnName("data_emprestimo").IsRequired();
        builder.Property(e => e.DataPrevistaDevolucao)
            .HasColumnName("data_prevista_devolucao").IsRequired();
        builder.Property(e => e.DataDevolucao).HasColumnName("data_devolucao");
        builder.Property(e => e.RenovacoesUtilizadas)
            .HasColumnName("renovacoes_utilizadas").IsRequired();
        builder.Property(e => e.Status).HasColumnName("status").HasMaxLength(20).IsRequired()
            .HasConversion<string>();

        // LeitorId referencia o usuário Identity; o Domain não conhece o Identity.
        builder.HasOne<UsuarioAplicacao>()
            .WithMany()
            .HasForeignKey(e => e.LeitorId)
            .HasConstraintName("fk_emprestimos_leitor")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.LeitorId, e.Status })
            .HasDatabaseName("ix_emprestimos_leitor_status");
        builder.HasIndex(e => new { e.LivroId, e.Status })
            .HasDatabaseName("ix_emprestimos_livro_status");
        builder.HasIndex(e => e.DataPrevistaDevolucao)
            .HasDatabaseName("ix_emprestimos_data_prevista_devolucao");
    }
}
