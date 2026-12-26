using Emprestimos.Application.Livros;

namespace Emprestimos.Web.Models.Livros;

/// <summary>Catálogo com o estado da busca/filtros para a URL e a paginação.</summary>
public sealed class CatalogoViewModel
{
    public required CatalogoDto Catalogo { get; init; }
    public string? Termo { get; init; }
    public string? Categoria { get; init; }
    public FiltroDisponibilidade Disponibilidade { get; init; }
    public OrdenacaoCatalogo Ordenacao { get; init; }
    public bool EhAdmin { get; init; }
}
