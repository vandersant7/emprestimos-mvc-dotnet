using Emprestimos.Application.Comum;

namespace Emprestimos.Application.Livros;

/// <summary>Casos de uso do catálogo de livros.</summary>
public interface ILivroService
{
    Task<CatalogoDto> ListarCatalogoAsync(
        FiltroCatalogo filtro, CancellationToken cancellationToken = default);

    /// <summary>Detalhes do livro; falha "livro_nao_encontrado" se inexistente ou excluído.</summary>
    Task<Resultado<LivroDetalhesDto>> ObterDetalhesAsync(
        Guid id, bool incluirHistorico, CancellationToken cancellationToken = default);

    Task<Resultado<Guid>> CriarAsync(
        DadosLivro dados, CancellationToken cancellationToken = default);

    Task<Resultado> EditarAsync(
        Guid id, DadosLivro dados, CancellationToken cancellationToken = default);

    Task<Resultado> ExcluirAsync(Guid id, CancellationToken cancellationToken = default);
}
