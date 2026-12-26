namespace Emprestimos.Application.Dashboard;

/// <summary>
/// Casos de uso de leitura do painel: dashboard gerencial do Admin e
/// resumo da área do leitor. A janela de "vencendo" e o cálculo de atraso
/// usam o relógio injetado (<see cref="TimeProvider"/>), nunca o relógio
/// do servidor direto, para serem testáveis.
/// </summary>
public interface IDashboardService
{
    /// <summary>Indicadores e listas do dashboard (somente Admin; política no controller).</summary>
    Task<DashboardAdminDto> ObterDashboardAdminAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Resumo dos empréstimos do usuário atual, sem dado de outros leitores.</summary>
    Task<ResumoLeitorDto> ObterResumoLeitorAsync(
        CancellationToken cancellationToken = default);
}
