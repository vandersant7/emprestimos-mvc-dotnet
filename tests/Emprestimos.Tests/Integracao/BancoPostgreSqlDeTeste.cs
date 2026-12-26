using Emprestimos.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Emprestimos.Tests.Integracao;

/// <summary>
/// Liga os testes contra um PostgreSQL real quando a variável de ambiente
/// EMPRESTIMOS_TESTES_POSTGRES está definida (é assim que o CI roda).
/// O valor é a connection string de um servidor onde o usuário pode criar
/// bancos (ex.: o service container do GitHub Actions); cada teste/fábrica
/// ganha um banco descartável próprio, apagado ao final. Sem a variável,
/// a suíte roda com EF InMemory e os testes só-PostgreSQL são pulados.
/// </summary>
public static class BancoPostgreSqlDeTeste
{
    public const string VariavelAmbiente = "EMPRESTIMOS_TESTES_POSTGRES";

    public static bool Disponivel =>
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(VariavelAmbiente));

    public static string CriarNomeBancoUnico() =>
        $"emprestimos_testes_{Guid.NewGuid():N}";

    /// <summary>Connection string do banco descartável indicado.</summary>
    public static string ConnectionStringPara(string nomeBanco)
    {
        string baseConexao = Environment.GetEnvironmentVariable(VariavelAmbiente)
            ?? throw new InvalidOperationException(
                $"Variável {VariavelAmbiente} não definida.");
        NpgsqlConnectionStringBuilder construtor = new(baseConexao)
        {
            Database = nomeBanco,
            // Sem pool: conexões fecham de verdade e o banco pode ser
            // apagado ao final do teste sem ficar preso.
            Pooling = false,
        };
        return construtor.ConnectionString;
    }

    public static EmprestimosDbContext CriarContexto(string nomeBanco)
    {
        DbContextOptions<EmprestimosDbContext> opcoes =
            new DbContextOptionsBuilder<EmprestimosDbContext>()
                .UseNpgsql(ConnectionStringPara(nomeBanco))
                .Options;
        return new EmprestimosDbContext(opcoes);
    }

    /// <summary>Apaga o banco descartável (best-effort, para não mascarar falha de teste).</summary>
    public static async Task ApagarBancoAsync(string nomeBanco)
    {
        try
        {
            string manutencao = ConnectionStringPara("postgres");
            await using NpgsqlConnection conexao = new(manutencao);
            await conexao.OpenAsync();
            await using NpgsqlCommand comando = new(
                $"DROP DATABASE IF EXISTS \"{nomeBanco}\" WITH (FORCE)", conexao);
            await comando.ExecuteNonQueryAsync();
        }
        catch (Exception)
        {
            // Banco de teste órfão no CI é inofensivo; localmente pode ser
            // apagado à mão. Nunca esconder o resultado do teste por isso.
        }
    }
}
