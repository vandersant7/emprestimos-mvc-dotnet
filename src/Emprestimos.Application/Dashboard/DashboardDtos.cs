using Emprestimos.Application.Emprestimos;

namespace Emprestimos.Application.Dashboard;

/// <summary>
/// Contagens do dashboard gerencial, calculadas no banco (sem carregar
/// entidades). "Atrasado" e "vencendo" são derivados do prazo vigente.
/// </summary>
public sealed record IndicadoresDashboard(
    int TotalLivros,
    int TotalExemplares,
    int ExemplaresDisponiveis,
    int EmprestimosAtivos,
    int EmprestimosAtrasados,
    int VencendoNosProximosDias,
    int TotalLeitores);

/// <summary>Livro com o total de empréstimos já registrados (ativos e devolvidos).</summary>
public sealed record LivroMaisEmprestadoDto(
    Guid LivroId,
    string Titulo,
    string Autor,
    int TotalEmprestimos);

/// <summary>Dashboard do Admin: indicadores reais e listas curtas acionáveis.</summary>
public sealed record DashboardAdminDto(
    IndicadoresDashboard Indicadores,
    IReadOnlyList<EmprestimoDto> Atrasados,
    IReadOnlyList<EmprestimoDto> ProximosVencimentos,
    IReadOnlyList<EmprestimoDto> DevolucoesRecentes,
    IReadOnlyList<LivroMaisEmprestadoDto> LivrosMaisEmprestados);

/// <summary>
/// Resumo da área do leitor: somente os empréstimos do próprio usuário.
/// </summary>
public sealed record ResumoLeitorDto(
    int EmprestimosAtivos,
    int EmprestimosAtrasados,
    EmprestimoDto? ProximoVencimento,
    int LivrosDevolvidos)
{
    public bool PossuiAtraso => EmprestimosAtrasados > 0;
}
