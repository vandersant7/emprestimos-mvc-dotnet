using Emprestimos.Application.Comum;

namespace Emprestimos.Application.Emprestimos;

/// <summary>
/// Casos de uso de empréstimo. A autorização por dono/papel é aplicada
/// aqui (além das políticas dos controllers): Leitor só mexe nos próprios
/// empréstimos e empréstimo alheio responde como inexistente.
/// </summary>
public interface IEmprestimoService
{
    /// <summary>
    /// Registra empréstimo do livro. Sem <paramref name="leitorIdDestino"/>,
    /// empresta para o usuário atual; com destino, só o Admin pode.
    /// </summary>
    Task<Resultado<Guid>> EmprestarAsync(
        Guid livroId, string? leitorIdDestino = null,
        CancellationToken cancellationToken = default);

    /// <summary>Renova por mais um prazo (dono ou Admin), respeitando as regras.</summary>
    Task<Resultado> RenovarAsync(Guid emprestimoId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registra a devolução (somente Admin). Devolver de novo falha com
    /// código "emprestimo_ja_devolvido", sem efeito na disponibilidade.
    /// </summary>
    Task<Resultado> DevolverAsync(Guid emprestimoId, CancellationToken cancellationToken = default);

    /// <summary>Detalhes para confirmação; alheio/inexistente falha como não encontrado.</summary>
    Task<Resultado<EmprestimoDto>> ObterDetalhesAsync(
        Guid emprestimoId, CancellationToken cancellationToken = default);

    /// <summary>Ativos e histórico do usuário atual.</summary>
    Task<MeusEmprestimosDto> ListarMeusAsync(CancellationToken cancellationToken = default);

    /// <summary>Lista gerencial (Admin) filtrada por situação.</summary>
    Task<IReadOnlyList<EmprestimoDto>> ListarGerencialAsync(
        SituacaoEmprestimo situacao, CancellationToken cancellationToken = default);

    /// <summary>Leitores para o Admin selecionar ao registrar um empréstimo.</summary>
    Task<IReadOnlyList<LeitorOpcaoDto>> ListarLeitoresAsync(
        CancellationToken cancellationToken = default);
}
