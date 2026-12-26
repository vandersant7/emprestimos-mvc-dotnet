using Emprestimos.Domain.Emprestimos;
using Emprestimos.Domain.Livros;
using Emprestimos.Infrastructure.Identidade;
using Emprestimos.Infrastructure.Persistencia.Configuracoes;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Emprestimos.Infrastructure.Persistencia;

public sealed class EmprestimosDbContext(DbContextOptions<EmprestimosDbContext> options)
    : IdentityDbContext<UsuarioAplicacao>(options)
{
    public DbSet<Livro> Livros => Set<Livro>();
    public DbSet<Emprestimo> Emprestimos => Set<Emprestimo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Identity primeiro: cria suas entidades; depois aplicamos os nomes
        // snake_case e as configurações do domínio.
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EmprestimosDbContext).Assembly);
        IdentidadeConfiguration.Configurar(modelBuilder);
    }
}
