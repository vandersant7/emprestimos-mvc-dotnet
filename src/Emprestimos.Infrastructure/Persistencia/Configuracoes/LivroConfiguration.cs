using Emprestimos.Domain.Livros;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Emprestimos.Infrastructure.Persistencia.Configuracoes;

public sealed class LivroConfiguration : IEntityTypeConfiguration<Livro>
{
    public void Configure(EntityTypeBuilder<Livro> builder)
    {
        builder.ToTable("livros", tabela =>
        {
            tabela.HasCheckConstraint(
                "ck_livros_quantidade_total", "quantidade_total >= 1");
            tabela.HasCheckConstraint(
                "ck_livros_quantidade_disponivel",
                "quantidade_disponivel >= 0 AND quantidade_disponivel <= quantidade_total");
            tabela.HasCheckConstraint(
                "ck_livros_ano_publicacao", "ano_publicacao >= 1500");
        });

        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(l => l.Titulo).HasColumnName("titulo")
            .HasMaxLength(Livro.TituloTamanhoMaximo).IsRequired();
        builder.Property(l => l.Autor).HasColumnName("autor")
            .HasMaxLength(Livro.AutorTamanhoMaximo).IsRequired();
        builder.Property(l => l.Isbn).HasColumnName("isbn").HasMaxLength(13).IsRequired()
            .HasConversion(isbn => isbn.Valor, valor => Isbn.Criar(valor));
        builder.Property(l => l.AnoPublicacao).HasColumnName("ano_publicacao").IsRequired();
        builder.Property(l => l.Categoria).HasColumnName("categoria")
            .HasMaxLength(Livro.CategoriaTamanhoMaximo).IsRequired();
        builder.Property(l => l.TituloBusca).HasColumnName("titulo_busca")
            .HasMaxLength(Livro.TituloTamanhoMaximo).IsRequired();
        builder.Property(l => l.AutorBusca).HasColumnName("autor_busca")
            .HasMaxLength(Livro.AutorTamanhoMaximo).IsRequired();
        builder.Property(l => l.CategoriaBusca).HasColumnName("categoria_busca")
            .HasMaxLength(Livro.CategoriaTamanhoMaximo).IsRequired();
        builder.Property(l => l.IsbnBusca).HasColumnName("isbn_busca")
            .HasMaxLength(13).IsRequired();
        builder.Property(l => l.QuantidadeTotal).HasColumnName("quantidade_total").IsRequired();
        builder.Property(l => l.QuantidadeDisponivel).HasColumnName("quantidade_disponivel").IsRequired();
        builder.Property(l => l.Excluido).HasColumnName("excluido").IsRequired();
        builder.Property(l => l.CriadoEm).HasColumnName("criado_em").IsRequired();
        builder.Property(l => l.AtualizadoEm).HasColumnName("atualizado_em").IsRequired();

        // Token de concorrência otimista do PostgreSQL: dois empréstimos
        // simultâneos do último exemplar não passam os dois.
        builder.Property<uint>("xmin").HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();

        // ISBN único apenas entre livros não excluídos.
        builder.HasIndex(l => l.Isbn).IsUnique()
            .HasFilter("excluido = false")
            .HasDatabaseName("ix_livros_isbn_unico");

        builder.HasIndex(l => l.TituloBusca).HasDatabaseName("ix_livros_titulo_busca");
        builder.HasIndex(l => l.AutorBusca).HasDatabaseName("ix_livros_autor_busca");
        builder.HasIndex(l => l.CategoriaBusca).HasDatabaseName("ix_livros_categoria_busca");
        builder.HasIndex(l => l.IsbnBusca).HasDatabaseName("ix_livros_isbn_busca");

        builder.HasMany(l => l.Emprestimos)
            .WithOne()
            .HasForeignKey(e => e.LivroId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(l => l.Emprestimos)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
