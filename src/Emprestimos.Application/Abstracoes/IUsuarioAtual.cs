namespace Emprestimos.Application.Abstracoes;

/// <summary>
/// Usuário autenticado da requisição atual, sem acoplar a aplicação ao
/// ASP.NET Core Identity ou ao HttpContext.
/// </summary>
public interface IUsuarioAtual
{
    bool Autenticado { get; }

    /// <summary>Id do usuário Identity; nulo para visitante.</summary>
    string? Id { get; }

    string? Nome { get; }

    IReadOnlyCollection<string> Papeis { get; }

    bool EhAdmin { get; }
}
