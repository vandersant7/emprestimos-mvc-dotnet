using Emprestimos.Application.Abstracoes;
using Emprestimos.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Emprestimos.Infrastructure.Identidade;

/// <summary>
/// Prepara o banco na subida da aplicação, de forma idempotente:
/// em desenvolvimento aplica as migrations (PostgreSQL) e cria as contas
/// demo se configuradas; os papéis Admin/Leitor são garantidos sempre,
/// pois o cadastro depende deles.
/// </summary>
public sealed class InicializadorBancoDados(
    EmprestimosDbContext contexto,
    RoleManager<IdentityRole> papeis,
    UserManager<UsuarioAplicacao> usuarios,
    IOptions<SeedDemoOptions> seedDemo,
    ILogger<InicializadorBancoDados> logger)
{
    public async Task ExecutarAsync(bool desenvolvimento, CancellationToken cancellationToken = default)
    {
        if (desenvolvimento)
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

        if (!desenvolvimento)
        {
            return;
        }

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
        await GarantirContaDemoAsync(opcoes.LeitorEmail, opcoes.LeitorSenha!, "Leitor", "Demo", Papeis.Leitor);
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

    private async Task GarantirContaDemoAsync(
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
                return;
            }

            logger.LogInformation("Conta demo {Papel} criada para desenvolvimento.", papel);
        }

        if (!await usuarios.IsInRoleAsync(usuario, papel))
        {
            await usuarios.AddToRoleAsync(usuario, papel);
        }
    }
}
