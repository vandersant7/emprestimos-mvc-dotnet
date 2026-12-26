using Emprestimos.Application.Emprestimos;
using Emprestimos.Application.Livros;
using Emprestimos.Domain.Emprestimos;

namespace Emprestimos.Application.Abstracoes;

/// <summary>Contrato específico de persistência de empréstimos.</summary>
public interface IEmprestimoRepository
{
    Task<Emprestimo?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Emprestimo>> ListarAtivosDoLeitorAsync(
        string leitorId, CancellationToken cancellationToken = default);

    Task<int> ContarAtivosDoLeitorAsync(string leitorId, CancellationToken cancellationToken = default);

    Task<bool> LeitorPossuiAtrasoAsync(
        string leitorId, DateTime agora, CancellationToken cancellationToken = default);

    Task<bool> LivroPossuiEmprestimoAtivoAsync(Guid livroId, CancellationToken cancellationToken = default);

    /// <summary>Histórico do livro com nome do leitor, do mais recente ao mais antigo.</summary>
    Task<IReadOnlyList<HistoricoEmprestimoDto>> ListarHistoricoDoLivroAsync(
        Guid livroId, DateTime agora, CancellationToken cancellationToken = default);

    /// <summary>Empréstimo com livro e leitor resolvidos, para exibição/confirmação.</summary>
    Task<EmprestimoDto?> ObterDetalhesAsync(
        Guid id, DateTime agora, CancellationToken cancellationToken = default);

    /// <summary>Todos os empréstimos do leitor (ativos e devolvidos), com livro resolvido.</summary>
    Task<IReadOnlyList<EmprestimoDto>> ListarDoLeitorAsync(
        string leitorId, DateTime agora, CancellationToken cancellationToken = default);

    /// <summary>Lista gerencial filtrada por situação, com livro e leitor resolvidos.</summary>
    Task<IReadOnlyList<EmprestimoDto>> ListarGerencialAsync(
        SituacaoEmprestimo situacao, DateTime agora,
        CancellationToken cancellationToken = default);

    void Adicionar(Emprestimo emprestimo);
}
