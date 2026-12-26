using Emprestimos.Application.Abstracoes;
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

    public void Adicionar(Emprestimo emprestimo) => context.Emprestimos.Add(emprestimo);
}
