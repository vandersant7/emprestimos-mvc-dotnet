using Microsoft.AspNetCore.Identity;

namespace Emprestimos.Infrastructure.Identidade;

/// <summary>Usuário do sistema. O e-mail é também o nome de usuário.</summary>
public sealed class UsuarioAplicacao : IdentityUser
{
    public const int NomeTamanhoMaximo = 100;

    public string Nome { get; set; } = string.Empty;

    public string Sobrenome { get; set; } = string.Empty;

    public string NomeCompleto => $"{Nome} {Sobrenome}".Trim();
}
