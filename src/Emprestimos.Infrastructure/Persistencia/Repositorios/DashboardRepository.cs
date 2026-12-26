using Emprestimos.Application.Abstracoes;
using Emprestimos.Application.Dashboard;
using Emprestimos.Application.Emprestimos;
using Emprestimos.Domain.Emprestimos;
using Microsoft.EntityFrameworkCore;

namespace Emprestimos.Infrastructure.Persistencia.Repositorios;

/// <summary>
/// Consultas do dashboard resolvidas no banco: contagens agregadas e
/// listas curtas com Take, sem carregar entidades em memória.
/// </summary>
public sealed class DashboardRepository(EmprestimosDbContext context) : IDashboardRepository
{
    public async Task<IndicadoresDashboard> ObterIndicadoresAsync(
        DateTime agora, DateTime limiteVencimento,
        CancellationToken cancellationToken = default)
    {
        int totalLivros = await context.Livros
            .CountAsync(l => !l.Excluido, cancellationToken);
        int totalExemplares = await context.Livros
            .Where(l => !l.Excluido)
            .SumAsync(l => (int?)l.QuantidadeTotal, cancellationToken) ?? 0;
        int exemplaresDisponiveis = await context.Livros
            .Where(l => !l.Excluido)
            .SumAsync(l => (int?)l.QuantidadeDisponivel, cancellationToken) ?? 0;
        int ativos = await context.Emprestimos
            .CountAsync(e => e.Status == StatusEmprestimo.Ativo, cancellationToken);
        int atrasados = await context.Emprestimos.CountAsync(
            e => e.Status == StatusEmprestimo.Ativo
                 && e.DataPrevistaDevolucao < agora,
            cancellationToken);
        int vencendo = await context.Emprestimos.CountAsync(
            e => e.Status == StatusEmprestimo.Ativo
                 && e.DataPrevistaDevolucao >= agora
                 && e.DataPrevistaDevolucao <= limiteVencimento,
            cancellationToken);
        int leitores = await (
            from usuarioPapel in context.UserRoles
            join papel in context.Roles on usuarioPapel.RoleId equals papel.Id
            where papel.Name == Papeis.Leitor
            select usuarioPapel.UserId)
            .CountAsync(cancellationToken);

        return new IndicadoresDashboard(
            totalLivros, totalExemplares, exemplaresDisponiveis,
            ativos, atrasados, vencendo, leitores);
    }

    public async Task<IReadOnlyList<EmprestimoDto>> ListarAtrasadosAsync(
        DateTime agora, int maximo, CancellationToken cancellationToken = default)
    {
        var linhas = await ConsultaDetalhes()
            .Where(e => e.Status == StatusEmprestimo.Ativo
                        && e.DataPrevistaDevolucao < agora)
            .OrderBy(e => e.DataPrevistaDevolucao)
            .Take(maximo)
            .ToListAsync(cancellationToken);
        return linhas.Select(l => ParaDto(l, agora)).ToList();
    }

    public async Task<IReadOnlyList<EmprestimoDto>> ListarProximosVencimentosAsync(
        DateTime agora, DateTime limiteVencimento, int maximo,
        CancellationToken cancellationToken = default)
    {
        var linhas = await ConsultaDetalhes()
            .Where(e => e.Status == StatusEmprestimo.Ativo
                        && e.DataPrevistaDevolucao >= agora
                        && e.DataPrevistaDevolucao <= limiteVencimento)
            .OrderBy(e => e.DataPrevistaDevolucao)
            .Take(maximo)
            .ToListAsync(cancellationToken);
        return linhas.Select(l => ParaDto(l, agora)).ToList();
    }

    public async Task<IReadOnlyList<EmprestimoDto>> ListarDevolucoesRecentesAsync(
        DateTime agora, int maximo, CancellationToken cancellationToken = default)
    {
        var linhas = await ConsultaDetalhes()
            .Where(e => e.Status == StatusEmprestimo.Devolvido)
            .OrderByDescending(e => e.DataDevolucao)
            .Take(maximo)
            .ToListAsync(cancellationToken);
        return linhas.Select(l => ParaDto(l, agora)).ToList();
    }

    public async Task<IReadOnlyList<LivroMaisEmprestadoDto>> ListarLivrosMaisEmprestadosAsync(
        int maximo, CancellationToken cancellationToken = default)
    {
        var ranking = await context.Emprestimos
            .AsNoTracking()
            .GroupBy(e => e.LivroId)
            .Select(g => new { LivroId = g.Key, Total = g.Count() })
            .OrderByDescending(g => g.Total)
            .Take(maximo)
            .ToListAsync(cancellationToken);

        if (ranking.Count == 0)
        {
            return [];
        }

        List<Guid> ids = ranking.Select(r => r.LivroId).ToList();
        var livros = await context.Livros
            .AsNoTracking()
            .Where(l => ids.Contains(l.Id))
            .Select(l => new { l.Id, l.Titulo, l.Autor })
            .ToListAsync(cancellationToken);

        return ranking
            .Select(r =>
            {
                var livro = livros.FirstOrDefault(l => l.Id == r.LivroId);
                return new LivroMaisEmprestadoDto(
                    r.LivroId,
                    livro?.Titulo ?? "Livro removido",
                    livro?.Autor ?? string.Empty,
                    r.Total);
            })
            .OrderByDescending(r => r.TotalEmprestimos)
            .ThenBy(r => r.Titulo, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>Mesma projeção de exibição do repositório de empréstimos.</summary>
    private IQueryable<LinhaEmprestimo> ConsultaDetalhes() =>
        context.Emprestimos
            .AsNoTracking()
            .Select(e => new LinhaEmprestimo
            {
                Id = e.Id,
                LivroId = e.LivroId,
                LivroTitulo = context.Livros
                    .Where(l => l.Id == e.LivroId)
                    .Select(l => l.Titulo)
                    .FirstOrDefault() ?? "Livro removido",
                LivroAutor = context.Livros
                    .Where(l => l.Id == e.LivroId)
                    .Select(l => l.Autor)
                    .FirstOrDefault() ?? string.Empty,
                LeitorId = e.LeitorId,
                LeitorNome = context.Users
                    .Where(u => u.Id == e.LeitorId)
                    .Select(u => u.Nome + " " + u.Sobrenome)
                    .FirstOrDefault(),
                DataEmprestimo = e.DataEmprestimo,
                DataPrevistaDevolucao = e.DataPrevistaDevolucao,
                DataDevolucao = e.DataDevolucao,
                RenovacoesUtilizadas = e.RenovacoesUtilizadas,
                Status = e.Status,
            });

    private static EmprestimoDto ParaDto(LinhaEmprestimo linha, DateTime agora)
    {
        bool ativo = linha.Status == StatusEmprestimo.Ativo;
        bool atrasado = ativo && linha.DataPrevistaDevolucao < agora;
        int diasAtraso = atrasado
            ? (int)Math.Ceiling((agora - linha.DataPrevistaDevolucao).TotalDays)
            : 0;
        int diasRestantes = ativo && !atrasado
            ? (int)Math.Ceiling((linha.DataPrevistaDevolucao - agora).TotalDays)
            : 0;

        return new EmprestimoDto(
            linha.Id,
            linha.LivroId,
            linha.LivroTitulo,
            linha.LivroAutor,
            linha.LeitorId,
            (linha.LeitorNome ?? "Leitor removido").Trim(),
            linha.DataEmprestimo,
            linha.DataPrevistaDevolucao,
            linha.DataDevolucao,
            linha.RenovacoesUtilizadas,
            ativo,
            atrasado,
            diasAtraso,
            diasRestantes);
    }

    private sealed class LinhaEmprestimo
    {
        public Guid Id { get; init; }
        public Guid LivroId { get; init; }
        public string LivroTitulo { get; init; } = string.Empty;
        public string LivroAutor { get; init; } = string.Empty;
        public string LeitorId { get; init; } = string.Empty;
        public string? LeitorNome { get; init; }
        public DateTime DataEmprestimo { get; init; }
        public DateTime DataPrevistaDevolucao { get; init; }
        public DateTime? DataDevolucao { get; init; }
        public int RenovacoesUtilizadas { get; init; }
        public StatusEmprestimo Status { get; init; }
    }
}
