using Emprestimos.Application.Dashboard;
using Emprestimos.Application.Emprestimos;

namespace Emprestimos.Application.Abstracoes;

/// <summary>
/// Consultas agregadas do dashboard: contagens e listas curtas resolvidas
/// no banco, sem carregar o acervo ou todos os empréstimos em memória.
/// </summary>
public interface IDashboardRepository
{
    /// <summary>
    /// Indicadores gerenciais no instante <paramref name="agora"/>; vencendo
    /// é empréstimo ativo com devolução prevista entre agora e
    /// <paramref name="limiteVencimento"/> (inclusive).
    /// </summary>
    Task<IndicadoresDashboard> ObterIndicadoresAsync(
        DateTime agora, DateTime limiteVencimento,
        CancellationToken cancellationToken = default);

    /// <summary>Atrasados mais antigos primeiro (maior atraso no topo).</summary>
    Task<IReadOnlyList<EmprestimoDto>> ListarAtrasadosAsync(
        DateTime agora, int maximo, CancellationToken cancellationToken = default);

    /// <summary>Ativos vencendo entre agora e o limite, do mais próximo ao mais distante.</summary>
    Task<IReadOnlyList<EmprestimoDto>> ListarProximosVencimentosAsync(
        DateTime agora, DateTime limiteVencimento, int maximo,
        CancellationToken cancellationToken = default);

    /// <summary>Devoluções mais recentes primeiro.</summary>
    Task<IReadOnlyList<EmprestimoDto>> ListarDevolucoesRecentesAsync(
        DateTime agora, int maximo, CancellationToken cancellationToken = default);

    /// <summary>Livros com mais empréstimos registrados (desempate pelo título).</summary>
    Task<IReadOnlyList<LivroMaisEmprestadoDto>> ListarLivrosMaisEmprestadosAsync(
        int maximo, CancellationToken cancellationToken = default);
}
