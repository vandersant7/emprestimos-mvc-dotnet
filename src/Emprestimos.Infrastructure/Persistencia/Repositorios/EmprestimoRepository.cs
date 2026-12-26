using Emprestimos.Application.Abstracoes;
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

    public void Adicionar(Emprestimo emprestimo) => context.Emprestimos.Add(emprestimo);
}
