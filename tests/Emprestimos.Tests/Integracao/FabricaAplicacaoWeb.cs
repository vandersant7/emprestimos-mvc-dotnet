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
/// Sobe a aplicação real para os testes de integração. Por padrão usa
/// banco em memória; com EMPRESTIMOS_TESTES_POSTGRES definida (CI), usa um
/// PostgreSQL real descartável por fábrica, com migrations aplicadas pelo
/// inicializador. O seed de desenvolvimento cria papéis e contas demo a
/// partir da configuração de teste abaixo (senhas só de teste).
/// </summary>
public sealed class FabricaAplicacaoWeb : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@emprestimos.local";
    public const string AdminSenha = "AdminTeste1";
    public const string LeitorEmail = "leitor@emprestimos.local";
    public const string LeitorSenha = "LeitorTeste1";

    private readonly string _banco = $"testes-{Guid.NewGuid()}";
    private readonly string? _bancoPostgreSql = BancoPostgreSqlDeTeste.Disponivel
        ? BancoPostgreSqlDeTeste.CriarNomeBancoUnico()
        : null;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configuracao) =>
        {
            configuracao.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _bancoPostgreSql is null
                    ? "Host=localhost;Database=testes;Username=testes;Password=testes"
                    : BancoPostgreSqlDeTeste.ConnectionStringPara(_bancoPostgreSql),
                ["SeedDemo:AdminEmail"] = AdminEmail,
                ["SeedDemo:AdminSenha"] = AdminSenha,
                ["SeedDemo:LeitorEmail"] = LeitorEmail,
                ["SeedDemo:LeitorSenha"] = LeitorSenha,
            });
        });

        // O DbContext é registrado explicitamente nos dois modos: a
        // connection string do appsettings.Development.json sobrescreveria
        // a coleção em memória acima. Com PostgreSQL, migrations e seed
        // rodam na subida pelo inicializador, como em produção/demo.
        builder.ConfigureServices(servicos =>
        {
            servicos.RemoveAll<DbContextOptions<EmprestimosDbContext>>();
            servicos.RemoveAll<IDbContextOptionsConfiguration<EmprestimosDbContext>>();
            servicos.RemoveAll<EmprestimosDbContext>();
            servicos.AddDbContext<EmprestimosDbContext>(opcoes =>
            {
                if (_bancoPostgreSql is null)
                {
                    opcoes.UseInMemoryDatabase(_banco);
                }
                else
                {
                    opcoes.UseNpgsql(
                        BancoPostgreSqlDeTeste.ConnectionStringPara(_bancoPostgreSql));
                }
            });
        });
    }

    public HttpClient CriarCliente() => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        HandleCookies = true,
    });

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && _bancoPostgreSql is not null)
        {
            BancoPostgreSqlDeTeste.ApagarBancoAsync(_bancoPostgreSql)
                .GetAwaiter().GetResult();
        }
    }
}
