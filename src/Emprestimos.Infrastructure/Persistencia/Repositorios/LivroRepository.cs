using Emprestimos.Application.Abstracoes;
using Emprestimos.Domain.Livros;
using Microsoft.EntityFrameworkCore;

namespace Emprestimos.Infrastructure.Persistencia.Repositorios;

public sealed class LivroRepository(EmprestimosDbContext context) : ILivroRepository
{
    public Task<Livro?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Livros.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public Task<bool> ExisteIsbnAsync(
        Isbn isbn, Guid? ignorarLivroId = null, CancellationToken cancellationToken = default) =>
        context.Livros.AnyAsync(
            l => !l.Excluido && l.Isbn == isbn && (ignorarLivroId == null || l.Id != ignorarLivroId),
            cancellationToken);

    public void Adicionar(Livro livro) => context.Livros.Add(livro);
}
