using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Emprestimos.Infrastructure.Persistencia;

/// <summary>
/// Permite gerar migrations com o dotnet-ef sem a aplicação no ar.
/// A connection string vem do ambiente; o padrão abaixo é só para
/// desenvolvimento local, combinando com o docker-compose.yml.
/// </summary>
public sealed class EmprestimosDbContextFactory : IDesignTimeDbContextFactory<EmprestimosDbContext>
{
    public EmprestimosDbContext CreateDbContext(string[] args)
    {
        string connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=emprestimos;Username=emprestimos;Password=emprestimos_dev";

        DbContextOptions<EmprestimosDbContext> options =
            new DbContextOptionsBuilder<EmprestimosDbContext>()
                .UseNpgsql(connectionString)
                .Options;

        return new EmprestimosDbContext(options);
    }
}
