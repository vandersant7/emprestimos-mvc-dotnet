using Emprestimos.Application.Livros;
using Microsoft.Extensions.DependencyInjection;

namespace Emprestimos.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ILivroService, LivroService>();
        return services;
    }
}
