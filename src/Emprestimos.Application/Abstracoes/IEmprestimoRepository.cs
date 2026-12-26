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

    void Adicionar(Emprestimo emprestimo);
}
