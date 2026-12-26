using Emprestimos.Domain.Emprestimos;
using Emprestimos.Domain.Livros;
using Microsoft.EntityFrameworkCore;

namespace Emprestimos.Infrastructure.Persistencia;

public sealed class EmprestimosDbContext(DbContextOptions<EmprestimosDbContext> options)
    : DbContext(options)
{
    public DbSet<Livro> Livros => Set<Livro>();
    public DbSet<Emprestimo> Emprestimos => Set<Emprestimo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EmprestimosDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
