using Emprestimos.Domain.Livros;

namespace Emprestimos.Application.Abstracoes;

/// <summary>Contrato específico de persistência de livros (sem repositório genérico).</summary>
public interface ILivroRepository
{
    Task<Livro?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Verifica ISBN repetido entre livros não excluídos, ignorando o próprio livro na edição.</summary>
    Task<bool> ExisteIsbnAsync(Isbn isbn, Guid? ignorarLivroId = null, CancellationToken cancellationToken = default);

    void Adicionar(Livro livro);
}
