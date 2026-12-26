using System.ComponentModel.DataAnnotations;
using Emprestimos.Application.Emprestimos;
using Emprestimos.Application.Livros;

namespace Emprestimos.Web.Models.Emprestimos;

/// <summary>Tela "Meus empréstimos": ativos e histórico do usuário atual.</summary>
public sealed class MeusEmprestimosViewModel
{
    public required MeusEmprestimosDto Emprestimos { get; init; }
}

/// <summary>Lista gerencial de empréstimos (Admin) com filtro por situação.</summary>
public sealed class GerencialEmprestimosViewModel
{
    public required IReadOnlyList<EmprestimoDto> Emprestimos { get; init; }
    public required SituacaoEmprestimo Situacao { get; init; }
}

/// <summary>Confirmação de empréstimo de um livro; Admin escolhe o leitor.</summary>
public sealed class EmprestarViewModel
{
    public required LivroDetalhesDto Livro { get; init; }
    public required bool EhAdmin { get; init; }
    public IReadOnlyList<LeitorOpcaoDto> Leitores { get; init; } = [];

    [Display(Name = "Leitor")]
    public string? LeitorId { get; set; }
}

/// <summary>Confirmação de renovação ou devolução de um empréstimo.</summary>
public sealed class ConfirmacaoEmprestimoViewModel
{
    public required EmprestimoDto Emprestimo { get; init; }
}
