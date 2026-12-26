namespace Emprestimos.Application.Emprestimos;

/// <summary>
/// Empréstimo para exibição, com livro e leitor já resolvidos.
/// "Atrasado" e os contadores de dias são calculados na consulta.
/// </summary>
public sealed record EmprestimoDto(
    Guid Id,
    Guid LivroId,
    string LivroTitulo,
    string LivroAutor,
    string LeitorId,
    string LeitorNome,
    DateTime DataEmprestimo,
    DateTime DataPrevistaDevolucao,
    DateTime? DataDevolucao,
    int RenovacoesUtilizadas,
    bool Ativo,
    bool Atrasado,
    int DiasDeAtraso,
    int DiasRestantes)
{
    public bool PodeRenovar => Ativo && !Atrasado && RenovacoesUtilizadas == 0;

    public string Situacao => Atrasado ? "Atrasado" : Ativo ? "Ativo" : "Devolvido";
}

/// <summary>Empréstimos do leitor atual: ativos e histórico de devolvidos.</summary>
public sealed record MeusEmprestimosDto(
    IReadOnlyList<EmprestimoDto> Ativos,
    IReadOnlyList<EmprestimoDto> Historico)
{
    public bool PossuiAtraso => Ativos.Any(e => e.Atrasado);
}

/// <summary>Filtro da lista gerencial de empréstimos (Admin).</summary>
public enum SituacaoEmprestimo
{
    Todos,
    Ativos,
    Atrasados,
    Devolvidos,
}

/// <summary>Leitor disponível para seleção pelo Admin ao registrar um empréstimo.</summary>
public sealed record LeitorOpcaoDto(string Id, string Nome, string Email);
