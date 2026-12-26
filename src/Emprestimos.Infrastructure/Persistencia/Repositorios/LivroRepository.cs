using Emprestimos.Application.Abstracoes;
using Emprestimos.Application.Livros;
using Emprestimos.Domain.Comum;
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

    public async Task<(IReadOnlyList<Livro> Itens, int Total)> ListarCatalogoAsync(
        FiltroCatalogo filtro, CancellationToken cancellationToken = default)
    {
        // Busca sobre as colunas normalizadas (minúsculas, sem acentos):
        // funciona igual no PostgreSQL e nos testes, sem extensão unaccent.
        IQueryable<Livro> consulta = context.Livros
            .AsNoTracking()
            .Where(l => !l.Excluido);

        string termo = TextoBusca.Normalizar(filtro.Termo);
        if (termo.Length > 0)
        {
            string termoIsbn = termo.Replace("-", string.Empty, StringComparison.Ordinal)
                                    .Replace(" ", string.Empty, StringComparison.Ordinal);
            // IsbnBusca (texto simples) em vez de Isbn.Valor: o value
            // object com conversão não traduz para SQL no PostgreSQL
            // (validado nos testes de integração contra banco real).
            consulta = consulta.Where(l =>
                l.TituloBusca.Contains(termo)
                || l.AutorBusca.Contains(termo)
                || l.IsbnBusca.Contains(termoIsbn));
        }

        string categoria = TextoBusca.Normalizar(filtro.Categoria);
        if (categoria.Length > 0)
        {
            consulta = consulta.Where(l => l.CategoriaBusca == categoria);
        }

        consulta = filtro.Disponibilidade switch
        {
            FiltroDisponibilidade.Disponiveis =>
                consulta.Where(l => l.QuantidadeDisponivel > 0),
            FiltroDisponibilidade.Indisponiveis =>
                consulta.Where(l => l.QuantidadeDisponivel == 0),
            _ => consulta,
        };

        int total = await consulta.CountAsync(cancellationToken);

        consulta = filtro.Ordenacao switch
        {
            OrdenacaoCatalogo.Autor => consulta
                .OrderBy(l => l.AutorBusca).ThenBy(l => l.TituloBusca),
            OrdenacaoCatalogo.AnoPublicacao => consulta
                .OrderByDescending(l => l.AnoPublicacao).ThenBy(l => l.TituloBusca),
            _ => consulta.OrderBy(l => l.TituloBusca),
        };

        List<Livro> itens = await consulta
            .Skip((filtro.Pagina - 1) * filtro.TamanhoPagina)
            .Take(filtro.TamanhoPagina)
            .ToListAsync(cancellationToken);

        return (itens, total);
    }

    public async Task<IReadOnlyList<string>> ListarCategoriasAsync(
        CancellationToken cancellationToken = default) =>
        await context.Livros
            .AsNoTracking()
            .Where(l => !l.Excluido)
            .Select(l => l.Categoria)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync(cancellationToken);

    public void Adicionar(Livro livro) => context.Livros.Add(livro);
}
