using Emprestimos.Application.Abstracoes;
using Emprestimos.Infrastructure.Identidade;
using Emprestimos.Infrastructure.Persistencia;
using Emprestimos.Infrastructure.Persistencia.Repositorios;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Emprestimos.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<EmprestimosDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<ILivroRepository, LivroRepository>();
        services.AddScoped<IEmprestimoRepository, EmprestimoRepository>();
        services.AddScoped<ILeitorRepository, LeitorRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddIdentity<UsuarioAplicacao, IdentityRole>(options =>
            {
                // E-mail é o login e precisa ser único.
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedAccount = false;

                // Política razoável para demonstração, sem exigências teatrais.
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                // Bloqueio temporário após tentativas repetidas de login.
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddEntityFrameworkStores<EmprestimosDbContext>()
            .AddDefaultTokenProviders()
            .AddErrorDescriber<ErrosIdentityPtBr>()
            .AddClaimsPrincipalFactory<UsuarioClaimsPrincipalFactory>();

        services.AddScoped<InicializadorBancoDados>();

        return services;
    }
}
