using Emprestimos.Application.Abstracoes;
using Emprestimos.Application.Emprestimos;
using Emprestimos.Application.Livros;
using Emprestimos.Domain.Emprestimos;
using Microsoft.EntityFrameworkCore;

namespace Emprestimos.Infrastructure.Persistencia.Repositorios;

public sealed class EmprestimoRepository(EmprestimosDbContext context) : IEmprestimoRepository
{
    public Task<Emprestimo?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Emprestimos.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Emprestimo>> ListarAtivosDoLeitorAsync(
        string leitorId, CancellationToken cancellationToken = default) =>
        await context.Emprestimos
            .Where(e => e.LeitorId == leitorId && e.Status == StatusEmprestimo.Ativo)
            .OrderBy(e => e.DataPrevistaDevolucao)
            .ToListAsync(cancellationToken);

    public Task<int> ContarAtivosDoLeitorAsync(
        string leitorId, CancellationToken cancellationToken = default) =>
        context.Emprestimos.CountAsync(
            e => e.LeitorId == leitorId && e.Status == StatusEmprestimo.Ativo, cancellationToken);

    public Task<bool> LeitorPossuiAtrasoAsync(
        string leitorId, DateTime agora, CancellationToken cancellationToken = default) =>
        context.Emprestimos.AnyAsync(
            e => e.LeitorId == leitorId
                 && e.Status == StatusEmprestimo.Ativo
                 && e.DataPrevistaDevolucao < agora,
            cancellationToken);

    public Task<bool> LivroPossuiEmprestimoAtivoAsync(
        Guid livroId, CancellationToken cancellationToken = default) =>
        context.Emprestimos.AnyAsync(
            e => e.LivroId == livroId && e.Status == StatusEmprestimo.Ativo, cancellationToken);

    public async Task<IReadOnlyList<HistoricoEmprestimoDto>> ListarHistoricoDoLivroAsync(
        Guid livroId, DateTime agora, CancellationToken cancellationToken = default)
    {
        var historico = await context.Emprestimos
            .AsNoTracking()
            .Where(e => e.LivroId == livroId)
            .OrderByDescending(e => e.DataEmprestimo)
            .Select(e => new
            {
                e.DataEmprestimo,
                e.DataPrevistaDevolucao,
                e.DataDevolucao,
                e.Status,
                LeitorNome = context.Users
                    .Where(u => u.Id == e.LeitorId)
                    .Select(u => u.Nome + " " + u.Sobrenome)
                    .FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        return historico.Select(e => new HistoricoEmprestimoDto(
            (e.LeitorNome ?? "Leitor removido").Trim(),
            e.DataEmprestimo,
            e.DataPrevistaDevolucao,
            e.DataDevolucao,
            e.Status == StatusEmprestimo.Ativo,
            e.Status == StatusEmprestimo.Ativo && e.DataPrevistaDevolucao < agora)).ToList();
    }

    public async Task<EmprestimoDto?> ObterDetalhesAsync(
        Guid id, DateTime agora, CancellationToken cancellationToken = default)
    {
        var linha = await ConsultaDetalhes()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        return linha is null ? null : ParaDto(linha, agora);
    }

    public async Task<IReadOnlyList<EmprestimoDto>> ListarDoLeitorAsync(
        string leitorId, DateTime agora, CancellationToken cancellationToken = default)
    {
        var linhas = await ConsultaDetalhes()
            .Where(e => e.LeitorId == leitorId)
            .OrderByDescending(e => e.DataEmprestimo)
            .ToListAsync(cancellationToken);
        return linhas.Select(l => ParaDto(l, agora)).ToList();
    }

    public async Task<IReadOnlyList<EmprestimoDto>> ListarGerencialAsync(
        SituacaoEmprestimo situacao, DateTime agora,
        CancellationToken cancellationToken = default)
    {
        IQueryable<LinhaEmprestimo> consulta = ConsultaDetalhes();
        consulta = situacao switch
        {
            SituacaoEmprestimo.Ativos =>
                consulta.Where(e => e.Status == StatusEmprestimo.Ativo),
            SituacaoEmprestimo.Atrasados => consulta.Where(e =>
                e.Status == StatusEmprestimo.Ativo && e.DataPrevistaDevolucao < agora),
            SituacaoEmprestimo.Devolvidos =>
                consulta.Where(e => e.Status == StatusEmprestimo.Devolvido),
            _ => consulta,
        };

        var linhas = await consulta
            .OrderBy(e => e.Status)
            .ThenBy(e => e.DataPrevistaDevolucao)
            .ToListAsync(cancellationToken);
        return linhas.Select(l => ParaDto(l, agora)).ToList();
    }

    public void Adicionar(Emprestimo emprestimo) => context.Emprestimos.Add(emprestimo);

    /// <summary>Projeção com título/autor do livro e nome do leitor resolvidos no banco.</summary>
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
