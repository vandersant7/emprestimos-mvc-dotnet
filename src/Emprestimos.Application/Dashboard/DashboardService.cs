using Emprestimos.Application.Abstracoes;
using Emprestimos.Application.Emprestimos;

namespace Emprestimos.Application.Dashboard;

public sealed class DashboardService(
    IDashboardRepository dashboard,
    IEmprestimoRepository emprestimos,
    IUsuarioAtual usuarioAtual,
    TimeProvider relogio) : IDashboardService
{
    /// <summary>Janela de alerta de vencimento exibida no dashboard.</summary>
    public const int DiasJanelaVencimento = 3;

    /// <summary>Tamanho das listas curtas do dashboard.</summary>
    public const int TamanhoLista = 5;

    public async Task<DashboardAdminDto> ObterDashboardAdminAsync(
        CancellationToken cancellationToken = default)
    {
        DateTime agora = relogio.GetUtcNow().UtcDateTime;
        DateTime limite = agora.AddDays(DiasJanelaVencimento);

        IndicadoresDashboard indicadores = await dashboard.ObterIndicadoresAsync(
            agora, limite, cancellationToken);
        IReadOnlyList<EmprestimoDto> atrasados = await dashboard.ListarAtrasadosAsync(
            agora, TamanhoLista, cancellationToken);
        IReadOnlyList<EmprestimoDto> vencimentos =
            await dashboard.ListarProximosVencimentosAsync(
                agora, limite, TamanhoLista, cancellationToken);
        IReadOnlyList<EmprestimoDto> devolucoes =
            await dashboard.ListarDevolucoesRecentesAsync(
                agora, TamanhoLista, cancellationToken);
        IReadOnlyList<LivroMaisEmprestadoDto> maisEmprestados =
            await dashboard.ListarLivrosMaisEmprestadosAsync(
                TamanhoLista, cancellationToken);

        return new DashboardAdminDto(
            indicadores, atrasados, vencimentos, devolucoes, maisEmprestados);
    }

    public async Task<ResumoLeitorDto> ObterResumoLeitorAsync(
        CancellationToken cancellationToken = default)
    {
        // Sem usuário autenticado não há resumo; o controller já exige login,
        // mas o serviço não vaza dado de ninguém se chamado fora desse fluxo.
        if (usuarioAtual.Id is not { Length: > 0 } leitorId)
        {
            return new ResumoLeitorDto(0, 0, null, 0);
        }

        DateTime agora = relogio.GetUtcNow().UtcDateTime;
        IReadOnlyList<EmprestimoDto> meus = await emprestimos.ListarDoLeitorAsync(
            leitorId, agora, cancellationToken);

        List<EmprestimoDto> ativos = meus
            .Where(e => e.Ativo)
            .OrderBy(e => e.DataPrevistaDevolucao)
            .ToList();

        return new ResumoLeitorDto(
            EmprestimosAtivos: ativos.Count,
            EmprestimosAtrasados: ativos.Count(e => e.Atrasado),
            // Próximo vencimento ignora os já atrasados (esses têm alerta próprio).
            ProximoVencimento: ativos.FirstOrDefault(e => !e.Atrasado),
            LivrosDevolvidos: meus.Count(e => !e.Ativo));
    }
}
