using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Emprestimos.Infrastructure.Identidade;

/// <summary>
/// Inclui o nome do usuário nas claims do cookie, para o layout e o
/// IUsuarioAtual exibirem o nome sem consultar o banco a cada requisição.
/// </summary>
public sealed class UsuarioClaimsPrincipalFactory(
    UserManager<UsuarioAplicacao> userManager,
    RoleManager<IdentityRole> roleManager,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<UsuarioAplicacao, IdentityRole>(userManager, roleManager, options)
{
    public const string ClaimNome = "nome";
    public const string ClaimNomeCompleto = "nome_completo";

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(UsuarioAplicacao user)
    {
        ClaimsIdentity identidade = await base.GenerateClaimsAsync(user);
        identidade.AddClaim(new Claim(ClaimNome, user.Nome));
        identidade.AddClaim(new Claim(ClaimNomeCompleto, user.NomeCompleto));
        return identidade;
    }
}
