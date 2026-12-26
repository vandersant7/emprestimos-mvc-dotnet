using Emprestimos.Application.Abstracoes;
using Emprestimos.Domain.Emprestimos;
using Emprestimos.Domain.Livros;
using Emprestimos.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Emprestimos.Infrastructure.Identidade;

/// <summary>
/// Prepara o banco na subida da aplicação, de forma idempotente.
/// Migrations e seed de demonstração são ligados por configuração
/// (padrão: só em desenvolvimento; o docker compose de demonstração liga
/// explicitamente). Os papéis Admin/Leitor são garantidos sempre, pois o
/// cadastro depende deles.
/// </summary>
public sealed class InicializadorBancoDados(
    EmprestimosDbContext contexto,
    RoleManager<IdentityRole> papeis,
    UserManager<UsuarioAplicacao> usuarios,
    IOptions<SeedDemoOptions> seedDemo,
    ILogger<InicializadorBancoDados> logger)
{
    public async Task ExecutarAsync(
        bool aplicarMigrations, bool executarSeedDemo, CancellationToken cancellationToken = default)
    {
        if (aplicarMigrations)
        {
            if (contexto.Database.ProviderName?.Contains("Npgsql", StringComparison.Ordinal) == true)
            {
                await contexto.Database.MigrateAsync(cancellationToken);
            }
            else
            {
                // Banco de teste (InMemory/SQLite): sem migrations relacionais.
                await contexto.Database.EnsureCreatedAsync(cancellationToken);
            }
        }

        await GarantirPapeisAsync();

        if (!executarSeedDemo)
        {
            return;
        }

        // Livros de demonstração para o catálogo não nascer vazio na
        // demonstração; clássicos reais, identificados como seed demo.
        await GarantirLivrosDemoAsync(cancellationToken);

        SeedDemoOptions opcoes = seedDemo.Value;
        if (!opcoes.Configurado)
        {
            logger.LogWarning(
                "Seed de demonstração não configurado: defina SeedDemo__AdminSenha e " +
                "SeedDemo__LeitorSenha (ambiente ou user-secrets) para criar as contas demo. " +
                "Nenhuma conta demo foi criada.");
            return;
        }

        await GarantirContaDemoAsync(opcoes.AdminEmail, opcoes.AdminSenha!, "Admin", "Demo", Papeis.Admin);
        UsuarioAplicacao? leitorDemo = await GarantirContaDemoAsync(
            opcoes.LeitorEmail, opcoes.LeitorSenha!, "Leitor", "Demo", Papeis.Leitor);
        if (leitorDemo is not null)
        {
            await GarantirEmprestimosDemoAsync(leitorDemo, cancellationToken);
        }
    }

    /// <summary>
    /// Empréstimos de demonstração (somente com o seed demo ligado) para o leitor
    /// demo: um dentro do prazo, um perto do vencimento e um atrasado,
    /// para as telas nascerem vivas. Idempotente por livro+leitor e com a
    /// disponibilidade dos livros coerente (a baixa é do próprio domínio).
    /// </summary>
    private async Task GarantirEmprestimosDemoAsync(
        UsuarioAplicacao leitor, CancellationToken cancellationToken)
    {
        // ISBN do livro demo e há quantos dias o empréstimo foi feito
        // (prazo de 14 dias: -2 vence em 12, -12 vence em 2, -20 atrasou há 6).
        (string Isbn, int DiasAtras)[] demo =
        [
            ("9788535902778", 2),   // Dom Casmurro: ativo, dentro do prazo
            ("9788595084742", 12),  // O Hobbit: perto do vencimento
            ("9780451524935", 20),  // 1984: atrasado
        ];

        DateTime agora = DateTime.UtcNow;
        bool adicionou = false;
        foreach ((string isbnTexto, int diasAtras) in demo)
        {
            Isbn isbn = Isbn.Criar(isbnTexto);
            Livro? livro = await contexto.Livros
                .FirstOrDefaultAsync(l => l.Isbn == isbn && !l.Excluido, cancellationToken);
            if (livro is null || !livro.TemExemplarDisponivel)
            {
                continue;
            }

            bool jaExiste = await contexto.Emprestimos.AnyAsync(
                e => e.LivroId == livro.Id && e.LeitorId == leitor.Id, cancellationToken);
            if (jaExiste)
            {
                continue;
            }

            contexto.Emprestimos.Add(
                Emprestimo.Criar(livro, leitor.Id, agora.AddDays(-diasAtras)));
            adicionou = true;
        }

        if (adicionou)
        {
            await contexto.SaveChangesAsync(cancellationToken);
            logger.LogInformation(
                "Empréstimos de demonstração inseridos para o leitor demo.");
        }
    }

    private async Task GarantirLivrosDemoAsync(CancellationToken cancellationToken)
    {
        // Seed de demonstração: clássicos com
        // ISBN válido, inseridos uma única vez (idempotente pelo ISBN).
        (string Titulo, string Autor, string Isbn, int Ano, string Categoria, int Quantidade)[] demo =
        [
            ("Dom Casmurro", "Machado de Assis", "9788535902778", 1899, "Romance", 3),
            ("Dom Quixote", "Miguel de Cervantes", "9780142437230", 1605, "Romance", 2),
            ("Orgulho e Preconceito", "Jane Austen", "9780141439518", 1813, "Romance", 2),
            ("1984", "George Orwell", "9780451524935", 1949, "Ficção", 4),
            ("O Sol é para Todos", "Harper Lee", "9780061120084", 1960, "Ficção", 2),
            ("O Hobbit", "J.R.R. Tolkien", "9788595084742", 1937, "Fantasia", 3),
            ("Código Limpo", "Robert C. Martin", "9780132350884", 2008, "Tecnologia", 2),
            ("O Programador Pragmático", "David Thomas e Andrew Hunt", "9780135957059", 2019, "Tecnologia", 1),
        ];

        DateTime agora = DateTime.UtcNow;
        bool adicionou = false;
        foreach (var item in demo)
        {
            Isbn isbn = Isbn.Criar(item.Isbn);
            bool existe = await contexto.Livros
                .AnyAsync(l => l.Isbn == isbn, cancellationToken);
            if (!existe)
            {
                contexto.Livros.Add(Livro.Criar(
                    item.Titulo, item.Autor, item.Isbn, item.Ano,
                    item.Categoria, item.Quantidade, agora));
                adicionou = true;
            }
        }

        if (adicionou)
        {
            await contexto.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Livros de demonstração inseridos no catálogo.");
        }
    }

    private async Task GarantirPapeisAsync()
    {
        foreach (string papel in new[] { Papeis.Admin, Papeis.Leitor })
        {
            if (!await papeis.RoleExistsAsync(papel))
            {
                IdentityResult resultado = await papeis.CreateAsync(new IdentityRole(papel));
                if (!resultado.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Não foi possível criar o papel {papel}: " +
                        string.Join("; ", resultado.Errors.Select(e => e.Description)));
                }
            }
        }
    }

    private async Task<UsuarioAplicacao?> GarantirContaDemoAsync(
        string email, string senha, string nome, string sobrenome, string papel)
    {
        UsuarioAplicacao? usuario = await usuarios.FindByEmailAsync(email);
        if (usuario is null)
        {
            usuario = new UsuarioAplicacao
            {
                UserName = email,
                Email = email,
                Nome = nome,
                Sobrenome = sobrenome,
                EmailConfirmed = true,
            };

            IdentityResult resultado = await usuarios.CreateAsync(usuario, senha);
            if (!resultado.Succeeded)
            {
                logger.LogWarning(
                    "Não foi possível criar a conta demo {Papel}: {Erros}",
                    papel,
                    string.Join("; ", resultado.Errors.Select(e => e.Description)));
                return null;
            }

            logger.LogInformation("Conta demo {Papel} criada (seed de demonstração).", papel);
        }

        if (!await usuarios.IsInRoleAsync(usuario, papel))
        {
            await usuarios.AddToRoleAsync(usuario, papel);
        }

        return usuario;
    }
}
