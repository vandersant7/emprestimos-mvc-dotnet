namespace Emprestimos.Application.Livros;

/// <summary>Dados de entrada para criar ou editar um livro.</summary>
public sealed record DadosLivro(
    string Titulo,
    string Autor,
    string Isbn,
    int AnoPublicacao,
    string Categoria,
    int QuantidadeTotal);

/// <summary>Linha do catálogo.</summary>
public sealed record LivroResumoDto(
    Guid Id,
    string Titulo,
    string Autor,
    string Isbn,
    int AnoPublicacao,
    string Categoria,
    int QuantidadeTotal,
    int QuantidadeDisponivel)
{
    public bool Disponivel => QuantidadeDisponivel > 0;
}

/// <summary>Detalhes de um livro, com histórico quando quem pede é Admin.</summary>
public sealed record LivroDetalhesDto(
    Guid Id,
    string Titulo,
    string Autor,
    string Isbn,
    int AnoPublicacao,
    string Categoria,
    int QuantidadeTotal,
    int QuantidadeDisponivel,
    DateTime CriadoEm,
    DateTime AtualizadoEm,
    IReadOnlyList<HistoricoEmprestimoDto>? Historico)
{
    public int QuantidadeEmprestada => QuantidadeTotal - QuantidadeDisponivel;
}

/// <summary>Empréstimo no histórico do livro (somente Admin).</summary>
public sealed record HistoricoEmprestimoDto(
    string LeitorNome,
    DateTime DataEmprestimo,
    DateTime DataPrevistaDevolucao,
    DateTime? DataDevolucao,
    bool Ativo,
    bool Atrasado);

public enum OrdenacaoCatalogo
{
    Titulo,
    Autor,
    AnoPublicacao,
}

public enum FiltroDisponibilidade
{
    Todos,
    Disponiveis,
    Indisponiveis,
}

/// <summary>Busca, filtros, ordenação e paginação do catálogo.</summary>
public sealed record FiltroCatalogo(
    string? Termo = null,
    string? Categoria = null,
    FiltroDisponibilidade Disponibilidade = FiltroDisponibilidade.Todos,
    OrdenacaoCatalogo Ordenacao = OrdenacaoCatalogo.Titulo,
    int Pagina = 1,
    int TamanhoPagina = 12);

/// <summary>Página de resultados com o total para montar a navegação.</summary>
public sealed record PaginaResultado<T>(
    IReadOnlyList<T> Itens,
    int TotalItens,
    int Pagina,
    int TamanhoPagina)
{
    public int TotalPaginas => TotalItens == 0
        ? 1
        : (int)Math.Ceiling(TotalItens / (double)TamanhoPagina);

    public bool TemPaginaAnterior => Pagina > 1;
    public bool TemProximaPagina => Pagina < TotalPaginas;
}

/// <summary>Catálogo paginado mais as categorias existentes para o filtro.</summary>
public sealed record CatalogoDto(
    PaginaResultado<LivroResumoDto> Pagina,
    IReadOnlyList<string> Categorias);
