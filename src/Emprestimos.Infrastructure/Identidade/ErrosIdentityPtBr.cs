using Microsoft.AspNetCore.Identity;

namespace Emprestimos.Infrastructure.Identidade;

/// <summary>Mensagens de erro do Identity em português.</summary>
public sealed class ErrosIdentityPtBr : IdentityErrorDescriber
{
    private static IdentityError Erro(string codigo, string descricao) =>
        new() { Code = codigo, Description = descricao };

    public override IdentityError DefaultError() =>
        Erro(nameof(DefaultError), "Ocorreu um erro inesperado. Tente novamente.");

    public override IdentityError ConcurrencyFailure() =>
        Erro(nameof(ConcurrencyFailure),
            "Os dados foram alterados por outra operação. Recarregue a página e tente novamente.");

    public override IdentityError PasswordMismatch() =>
        Erro(nameof(PasswordMismatch), "A senha atual está incorreta.");

    public override IdentityError InvalidToken() =>
        Erro(nameof(InvalidToken), "O código informado é inválido.");

    public override IdentityError LoginAlreadyAssociated() =>
        Erro(nameof(LoginAlreadyAssociated), "Este login já está associado a outra conta.");

    public override IdentityError InvalidUserName(string? userName) =>
        Erro(nameof(InvalidUserName), "O e-mail informado é inválido.");

    public override IdentityError InvalidEmail(string? email) =>
        Erro(nameof(InvalidEmail), "O e-mail informado é inválido.");

    public override IdentityError DuplicateUserName(string userName) =>
        Erro(nameof(DuplicateUserName), "Já existe uma conta com este e-mail.");

    public override IdentityError DuplicateEmail(string email) =>
        Erro(nameof(DuplicateEmail), "Já existe uma conta com este e-mail.");

    public override IdentityError InvalidRoleName(string? role) =>
        Erro(nameof(InvalidRoleName), "O papel informado é inválido.");

    public override IdentityError DuplicateRoleName(string role) =>
        Erro(nameof(DuplicateRoleName), "Este papel já existe.");

    public override IdentityError UserAlreadyHasPassword() =>
        Erro(nameof(UserAlreadyHasPassword), "Esta conta já possui senha definida.");

    public override IdentityError UserLockoutNotEnabled() =>
        Erro(nameof(UserLockoutNotEnabled), "O bloqueio de conta não está habilitado.");

    public override IdentityError UserAlreadyInRole(string role) =>
        Erro(nameof(UserAlreadyInRole), "O usuário já possui este papel.");

    public override IdentityError UserNotInRole(string role) =>
        Erro(nameof(UserNotInRole), "O usuário não possui este papel.");

    public override IdentityError PasswordTooShort(int length) =>
        Erro(nameof(PasswordTooShort), $"A senha deve ter no mínimo {length} caracteres.");

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        Erro(nameof(PasswordRequiresUniqueChars),
            $"A senha deve usar pelo menos {uniqueChars} caracteres diferentes.");

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        Erro(nameof(PasswordRequiresNonAlphanumeric),
            "A senha deve conter pelo menos um caractere especial.");

    public override IdentityError PasswordRequiresDigit() =>
        Erro(nameof(PasswordRequiresDigit), "A senha deve conter pelo menos um número.");

    public override IdentityError PasswordRequiresLower() =>
        Erro(nameof(PasswordRequiresLower),
            "A senha deve conter pelo menos uma letra minúscula.");

    public override IdentityError PasswordRequiresUpper() =>
        Erro(nameof(PasswordRequiresUpper),
            "A senha deve conter pelo menos uma letra maiúscula.");
}
