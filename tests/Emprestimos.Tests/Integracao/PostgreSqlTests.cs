using Emprestimos.Application.Abstracoes;
using Emprestimos.Application.Livros;
using Emprestimos.Domain.Emprestimos;
using Emprestimos.Domain.Livros;
using Emprestimos.Infrastructure.Identidade;
using Emprestimos.Infrastructure.Persistencia;
using Emprestimos.Infrastructure.Persistencia.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace Emprestimos.Tests.Integracao;

/// <summary>
/// Testes que só fazem sentido num PostgreSQL real: migrations em banco
/// vazio, tradução SQL da busca, índice único parcial de ISBN e o token
/// de concorrência xmin. Sem EMPRESTIMOS_TESTES_POSTGRES eles são pulados
/// (o CI define a variável e roda todos).
/// </summary>
public sealed class PostgreSqlTests
{
    private static readonly DateTime Agora =
        new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Migrations_BancoVazio_AplicaTodasSemPendentes()
    {
        GarantirPostgreSql();
        string banco = BancoPostgreSqlDeTeste.CriarNomeBancoUnico();
        try
        {
            await using EmprestimosDbContext contexto =
                BancoPostgreSqlDeTeste.CriarContexto(banco);
            CancellationToken ct = TestContext.Current.CancellationToken;

            await contexto.Database.MigrateAsync(ct);

            Assert.Empty(await contexto.Database.GetPendingMigrationsAsync(ct));
            Assert.True((await contexto.Database.GetAppliedMigrationsAsync(ct)).Count() >= 3);
            Assert.Equal(0, await contexto.Livros.CountAsync(ct));
            Assert.Equal(0, await contexto.Emprestimos.CountAsync(ct));
        }
        finally
        {
            await BancoPostgreSqlDeTeste.ApagarBancoAsync(banco);
        }
    }

    [Fact]
    public async Task BuscaSemAcento_PostgreSql_EncontraPorTituloAutorECategoria()
    {
        GarantirPostgreSql();
        string banco = BancoPostgreSqlDeTeste.CriarNomeBancoUnico();
        try
        {
            await PrepararBancoAsync(banco, quantidadeExemplares: 2);
            await using EmprestimosDbContext contexto =
                BancoPostgreSqlDeTeste.CriarContexto(banco);
            LivroRepository repositorio = new(contexto);
            CancellationToken ct = TestContext.Current.CancellationToken;

            (IReadOnlyList<Livro> porTitulo, int totalTitulo) =
                await repositorio.ListarCatalogoAsync(
                    new FiltroCatalogo(Termo: "memorias postumas"), ct);
            Assert.Equal(1, totalTitulo);
            Assert.Equal("Memórias Póstumas de Brás Cubas", porTitulo[0].Titulo);

            (_, int totalAutor) = await repositorio.ListarCatalogoAsync(
                new FiltroCatalogo(Termo: "MACHADO"), ct);
            Assert.Equal(1, totalAutor);

            (_, int totalCategoria) = await repositorio.ListarCatalogoAsync(
                new FiltroCatalogo(Categoria: "romance"), ct);
            Assert.Equal(1, totalCategoria);
        }
        finally
        {
            await BancoPostgreSqlDeTeste.ApagarBancoAsync(banco);
        }
    }

    [Fact]
    public async Task IsbnDuplicado_PostgreSql_ViolaIndiceUnicoEAposExcluirLibera()
    {
        GarantirPostgreSql();
        string banco = BancoPostgreSqlDeTeste.CriarNomeBancoUnico();
        try
        {
            (Guid livroId, _) = await PrepararBancoAsync(banco, quantidadeExemplares: 1);
            CancellationToken ct = TestContext.Current.CancellationToken;

            // Mesmo ISBN em livro ativo: o índice único parcial barra no banco,
            // mesmo pulando a verificação prévia da aplicação.
            await using (EmprestimosDbContext contexto =
                BancoPostgreSqlDeTeste.CriarContexto(banco))
            {
                contexto.Livros.Add(Livro.Criar(
                    "Outra edição", "Machado de Assis", "9788535914849",
                    1881, "Romance", 1, Agora));
                UnitOfWork unitOfWork = new(contexto);
                await Assert.ThrowsAsync<ViolacaoUnicidadeException>(
                    () => unitOfWork.SalvarAlteracoesAsync(ct));
            }

            // Excluído logicamente, o ISBN volta a ficar livre (índice parcial).
            await using (EmprestimosDbContext contexto =
                BancoPostgreSqlDeTeste.CriarContexto(banco))
            {
                Livro original = await contexto.Livros.SingleAsync(
                    l => l.Id == livroId, ct);
                original.Excluir(possuiEmprestimoAtivo: false, Agora);
                await contexto.SaveChangesAsync(ct);
            }

            await using (EmprestimosDbContext contexto =
                BancoPostgreSqlDeTeste.CriarContexto(banco))
            {
                contexto.Livros.Add(Livro.Criar(
                    "Outra edição", "Machado de Assis", "9788535914849",
                    1881, "Romance", 1, Agora));
                await contexto.SaveChangesAsync(ct);
                Assert.Equal(
                    1,
                    await contexto.Livros.CountAsync(l => !l.Excluido, ct));
            }
        }
        finally
        {
            await BancoPostgreSqlDeTeste.ApagarBancoAsync(banco);
        }
    }

    [Fact]
    public async Task FluxoEmprestarDevolver_PostgreSql_AtualizaDisponibilidade()
    {
        GarantirPostgreSql();
        string banco = BancoPostgreSqlDeTeste.CriarNomeBancoUnico();
        try
        {
            (Guid livroId, string leitorId) =
                await PrepararBancoAsync(banco, quantidadeExemplares: 1);
            CancellationToken ct = TestContext.Current.CancellationToken;
            Guid emprestimoId;

            await using (EmprestimosDbContext contexto =
                BancoPostgreSqlDeTeste.CriarContexto(banco))
            {
                Livro livro = await contexto.Livros.SingleAsync(l => l.Id == livroId, ct);
                Emprestimo emprestimo = Emprestimo.Criar(livro, leitorId, Agora);
                emprestimoId = emprestimo.Id;
                contexto.Emprestimos.Add(emprestimo);
                await contexto.SaveChangesAsync(ct);
            }

            await using (EmprestimosDbContext contexto =
                BancoPostgreSqlDeTeste.CriarContexto(banco))
            {
                Livro livro = await contexto.Livros
                    .AsNoTracking().SingleAsync(l => l.Id == livroId, ct);
                Emprestimo emprestimo = await contexto.Emprestimos
                    .AsNoTracking().SingleAsync(e => e.Id == emprestimoId, ct);
                Assert.Equal(0, livro.QuantidadeDisponivel);
                Assert.Equal(StatusEmprestimo.Ativo, emprestimo.Status);
                Assert.Equal(Agora.AddDays(14), emprestimo.DataPrevistaDevolucao);
            }

            await using (EmprestimosDbContext contexto =
                BancoPostgreSqlDeTeste.CriarContexto(banco))
            {
                Livro livro = await contexto.Livros.SingleAsync(l => l.Id == livroId, ct);
                Emprestimo emprestimo = await contexto.Emprestimos
                    .SingleAsync(e => e.Id == emprestimoId, ct);
                emprestimo.Devolver(livro, Agora.AddDays(10));
                await contexto.SaveChangesAsync(ct);
            }

            await using (EmprestimosDbContext contexto =
                BancoPostgreSqlDeTeste.CriarContexto(banco))
            {
                Livro livro = await contexto.Livros
                    .AsNoTracking().SingleAsync(l => l.Id == livroId, ct);
                Emprestimo emprestimo = await contexto.Emprestimos
                    .AsNoTracking().SingleAsync(e => e.Id == emprestimoId, ct);
                Assert.Equal(1, livro.QuantidadeDisponivel);
                Assert.Equal(StatusEmprestimo.Devolvido, emprestimo.Status);
                Assert.Equal(Agora.AddDays(10), emprestimo.DataDevolucao);
            }
        }
        finally
        {
            await BancoPostgreSqlDeTeste.ApagarBancoAsync(banco);
        }
    }

    [Fact]
    public async Task ConcorrenciaUltimoExemplar_PostgreSql_UmFalhaComConflito()
    {
        GarantirPostgreSql();
        string banco = BancoPostgreSqlDeTeste.CriarNomeBancoUnico();
        try
        {
            (Guid livroId, string leitorId) =
                await PrepararBancoAsync(banco, quantidadeExemplares: 1);
            string outroLeitorId = await AdicionarLeitorAsync(banco, "outra@testes.local");
            CancellationToken ct = TestContext.Current.CancellationToken;

            // Dois contextos leem o mesmo último exemplar "ao mesmo tempo".
            await using EmprestimosDbContext contexto1 =
                BancoPostgreSqlDeTeste.CriarContexto(banco);
            await using EmprestimosDbContext contexto2 =
                BancoPostgreSqlDeTeste.CriarContexto(banco);
            Livro livro1 = await contexto1.Livros.SingleAsync(l => l.Id == livroId, ct);
            Livro livro2 = await contexto2.Livros.SingleAsync(l => l.Id == livroId, ct);
            contexto1.Emprestimos.Add(Emprestimo.Criar(livro1, leitorId, Agora));
            contexto2.Emprestimos.Add(Emprestimo.Criar(livro2, outroLeitorId, Agora));

            // O primeiro confirma; o segundo bate no token xmin do livro.
            await new UnitOfWork(contexto1).SalvarAlteracoesAsync(ct);
            await Assert.ThrowsAsync<ConflitoConcorrenciaException>(
                () => new UnitOfWork(contexto2).SalvarAlteracoesAsync(ct));

            await using EmprestimosDbContext conferencia =
                BancoPostgreSqlDeTeste.CriarContexto(banco);
            Assert.Equal(
                1,
                await conferencia.Emprestimos.CountAsync(
                    e => e.Status == StatusEmprestimo.Ativo, ct));
            Livro livro = await conferencia.Livros
                .AsNoTracking().SingleAsync(l => l.Id == livroId, ct);
            Assert.Equal(0, livro.QuantidadeDisponivel);
        }
        finally
        {
            await BancoPostgreSqlDeTeste.ApagarBancoAsync(banco);
        }
    }

    private static void GarantirPostgreSql() =>
        Assert.SkipUnless(
            BancoPostgreSqlDeTeste.Disponivel,
            $"Defina {BancoPostgreSqlDeTeste.VariavelAmbiente} para rodar " +
            "os testes contra PostgreSQL real (o CI define).");

    /// <summary>Migrations num banco novo + um livro e um leitor de teste.</summary>
    private static async Task<(Guid LivroId, string LeitorId)> PrepararBancoAsync(
        string banco, int quantidadeExemplares)
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        await using EmprestimosDbContext contexto =
            BancoPostgreSqlDeTeste.CriarContexto(banco);
        await contexto.Database.MigrateAsync(ct);

        UsuarioAplicacao leitor = NovoLeitor("leitor@testes.local");
        Livro livro = Livro.Criar(
            "Memórias Póstumas de Brás Cubas", "Machado de Assis",
            "9788535914849", 1881, "Romance", quantidadeExemplares, Agora);
        contexto.Users.Add(leitor);
        contexto.Livros.Add(livro);
        await contexto.SaveChangesAsync(ct);
        return (livro.Id, leitor.Id);
    }

    private static async Task<string> AdicionarLeitorAsync(string banco, string email)
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        await using EmprestimosDbContext contexto =
            BancoPostgreSqlDeTeste.CriarContexto(banco);
        UsuarioAplicacao leitor = NovoLeitor(email);
        contexto.Users.Add(leitor);
        await contexto.SaveChangesAsync(ct);
        return leitor.Id;
    }

    private static UsuarioAplicacao NovoLeitor(string email) => new()
    {
        Id = Guid.NewGuid().ToString(),
        UserName = email,
        NormalizedUserName = email.ToUpperInvariant(),
        Email = email,
        NormalizedEmail = email.ToUpperInvariant(),
        EmailConfirmed = true,
        Nome = "Leitor",
        Sobrenome = "Teste",
        SecurityStamp = Guid.NewGuid().ToString(),
    };
}
