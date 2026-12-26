using Emprestimos.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Emprestimos.Tests.Integracao;

/// <summary>
/// Sobe a aplicação real com banco em memória no lugar do PostgreSQL.
/// O seed de desenvolvimento cria papéis e contas demo a partir da
/// configuração de teste abaixo (senhas só de teste, nunca de produção).
/// </summary>
public sealed class FabricaAplicacaoWeb : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@emprestimos.local";
    public const string AdminSenha = "AdminTeste1";
    public const string LeitorEmail = "leitor@emprestimos.local";
    public const string LeitorSenha = "LeitorTeste1";

    private readonly string _banco = $"testes-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configuracao) =>
        {
            configuracao.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Host=localhost;Database=testes;Username=testes;Password=testes",
                ["SeedDemo:AdminEmail"] = AdminEmail,
                ["SeedDemo:AdminSenha"] = AdminSenha,
                ["SeedDemo:LeitorEmail"] = LeitorEmail,
                ["SeedDemo:LeitorSenha"] = LeitorSenha,
            });
        });

        builder.ConfigureServices(servicos =>
        {
            servicos.RemoveAll<DbContextOptions<EmprestimosDbContext>>();
            servicos.RemoveAll<IDbContextOptionsConfiguration<EmprestimosDbContext>>();
            servicos.RemoveAll<EmprestimosDbContext>();
            servicos.AddDbContext<EmprestimosDbContext>(opcoes =>
                opcoes.UseInMemoryDatabase(_banco));
        });
    }

    public HttpClient CriarCliente() => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        HandleCookies = true,
    });
}
