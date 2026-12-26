using Emprestimos.Application.Emprestimos;

namespace Emprestimos.Application.Abstracoes;

/// <summary>
/// Consulta de leitores (usuários com papel Leitor) para o Admin registrar
/// empréstimos em nome de outra pessoa, sem acoplar a aplicação ao Identity.
/// </summary>
public interface ILeitorRepository
{
    /// <summary>Leitores em ordem alfabética, para a seleção do Admin.</summary>
    Task<IReadOnlyList<LeitorOpcaoDto>> ListarLeitoresAsync(
        CancellationToken cancellationToken = default);

    /// <summary>True se o id é de um usuário existente com papel Leitor.</summary>
    Task<bool> EhLeitorAsync(string usuarioId, CancellationToken cancellationToken = default);
}
