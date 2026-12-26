using System.Security.Claims;
using Emprestimos.Application.Abstracoes;
using Emprestimos.Infrastructure.Identidade;

namespace Emprestimos.Web.Seguranca;

/// <summary>Lê o usuário atual das claims do cookie de autenticação.</summary>
public sealed class UsuarioAtual(IHttpContextAccessor httpContextAccessor) : IUsuarioAtual
{
    private ClaimsPrincipal? Usuario => httpContextAccessor.HttpContext?.User;

    public bool Autenticado => Usuario?.Identity?.IsAuthenticated == true;

    public string? Id => Usuario?.FindFirstValue(ClaimTypes.NameIdentifier);

    public string? Nome =>
        Usuario?.FindFirstValue(UsuarioClaimsPrincipalFactory.ClaimNomeCompleto)
        ?? Usuario?.Identity?.Name;

    public IReadOnlyCollection<string> Papeis =>
        Usuario?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray() ?? [];

    public bool EhAdmin => Usuario?.IsInRole(Application.Abstracoes.Papeis.Admin) == true;
}
