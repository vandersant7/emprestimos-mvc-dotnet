using Emprestimos.Domain.Comum;
using Emprestimos.Domain.Emprestimos;

namespace Emprestimos.Domain.Livros;

/// <summary>
/// Livro do catálogo, com controle de exemplares. A disponibilidade é
/// protegida pela invariante 0 &lt;= disponível &lt;= total e só muda por
/// empréstimo, devolução ou alteração consciente da quantidade total.
/// </summary>
public sealed class Livro
{
    public const int TituloTamanhoMaximo = 300;
    public const int AutorTamanhoMaximo = 200;
    public const int CategoriaTamanhoMaximo = 100;
    public const int AnoPublicacaoMinimo = 1500;

    private readonly List<Emprestimo> _emprestimos = [];

    // Construtor para o EF Core materializar a entidade.
    private Livro()
    {
        Titulo = string.Empty;
        Autor = string.Empty;
        Categoria = string.Empty;
        TituloBusca = string.Empty;
        AutorBusca = string.Empty;
        CategoriaBusca = string.Empty;
        IsbnBusca = string.Empty;
    }

    private Livro(
        string titulo, string autor, Isbn isbn, int anoPublicacao,
        string categoria, int quantidadeTotal, DateTime agora)
    {
        Id = Guid.NewGuid();
        Titulo = titulo;
        Autor = autor;
        Isbn = isbn;
        AnoPublicacao = anoPublicacao;
        Categoria = categoria;
        QuantidadeTotal = quantidadeTotal;
        QuantidadeDisponivel = quantidadeTotal;
        CriadoEm = agora;
        AtualizadoEm = agora;
        AtualizarTextosDeBusca();
    }

    public Guid Id { get; private set; }
    public string Titulo { get; private set; }
    public string Autor { get; private set; }
    public Isbn Isbn { get; private set; }
    public int AnoPublicacao { get; private set; }
    public string Categoria { get; private set; }

    /// <summary>Título normalizado (minúsculas, sem acentos) para a busca do catálogo.</summary>
    public string TituloBusca { get; private set; } = string.Empty;

    /// <summary>Autor normalizado (minúsculas, sem acentos) para a busca do catálogo.</summary>
    public string AutorBusca { get; private set; } = string.Empty;

    /// <summary>Categoria normalizada, para filtro sem diferenciar acento/caixa.</summary>
    public string CategoriaBusca { get; private set; } = string.Empty;

    /// <summary>
    /// ISBN como texto pesquisável. Duplica a coluna do ISBN porque acessar
    /// Isbn.Valor numa consulta não traduz para SQL (value object com
    /// conversão); esta coluna simples traduz, como as demais *_busca.
    /// </summary>
    public string IsbnBusca { get; private set; } = string.Empty;
    public int QuantidadeTotal { get; private set; }
    public int QuantidadeDisponivel { get; private set; }
    public bool Excluido { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    public IReadOnlyCollection<Emprestimo> Emprestimos => _emprestimos;

    public int QuantidadeEmprestada => QuantidadeTotal - QuantidadeDisponivel;

    public bool TemExemplarDisponivel => !Excluido && QuantidadeDisponivel > 0;

    public static Livro Criar(
        string titulo, string autor, string isbn, int anoPublicacao,
        string categoria, int quantidadeTotal, DateTime agora)
    {
        Validacao.GarantirUtc(agora, nameof(agora));
        return new Livro(
            Validacao.TextoObrigatorio(titulo, "título", TituloTamanhoMaximo),
            Validacao.TextoObrigatorio(autor, "autor", AutorTamanhoMaximo),
            Isbn.Criar(isbn),
            ValidarAnoPublicacao(anoPublicacao, agora),
            Validacao.TextoObrigatorio(categoria, "categoria", CategoriaTamanhoMaximo),
            ValidarQuantidadeTotal(quantidadeTotal),
            agora);
    }

    public void AtualizarDados(
        string titulo, string autor, string isbn, int anoPublicacao,
        string categoria, DateTime agora)
    {
        GarantirNaoExcluido();
        Validacao.GarantirUtc(agora, nameof(agora));
        Titulo = Validacao.TextoObrigatorio(titulo, "título", TituloTamanhoMaximo);
        Autor = Validacao.TextoObrigatorio(autor, "autor", AutorTamanhoMaximo);
        Isbn = Isbn.Criar(isbn);
        AnoPublicacao = ValidarAnoPublicacao(anoPublicacao, agora);
        Categoria = Validacao.TextoObrigatorio(categoria, "categoria", CategoriaTamanhoMaximo);
        AtualizadoEm = agora;
        AtualizarTextosDeBusca();
    }

    /// <summary>
    /// Ajusta o total de exemplares preservando os emprestados: a
    /// disponibilidade muda apenas pela diferença, nunca é resetada.
    /// </summary>
    public void AlterarQuantidadeTotal(int novaQuantidadeTotal, DateTime agora)
    {
        GarantirNaoExcluido();
        Validacao.GarantirUtc(agora, nameof(agora));
        ValidarQuantidadeTotal(novaQuantidadeTotal);

        if (novaQuantidadeTotal < QuantidadeEmprestada)
        {
            throw ErrosDominio.QuantidadeAbaixoDosEmprestados(QuantidadeEmprestada);
        }

        QuantidadeDisponivel += novaQuantidadeTotal - QuantidadeTotal;
        QuantidadeTotal = novaQuantidadeTotal;
        AtualizadoEm = agora;
    }

    internal void RegistrarEmprestimo(DateTime agora)
    {
        GarantirNaoExcluido();
        Validacao.GarantirUtc(agora, nameof(agora));
        if (QuantidadeDisponivel <= 0)
        {
            throw ErrosDominio.SemExemplaresDisponiveis();
        }

        QuantidadeDisponivel--;
        AtualizadoEm = agora;
    }

    internal void RegistrarDevolucao(DateTime agora)
    {
        Validacao.GarantirUtc(agora, nameof(agora));
        if (QuantidadeDisponivel >= QuantidadeTotal)
        {
            throw ErrosDominio.TodosExemplaresDisponiveis();
        }

        QuantidadeDisponivel++;
        AtualizadoEm = agora;
    }

    /// <summary>Exclusão lógica. Quem chama informa se há empréstimo ativo (consulta da aplicação).</summary>
    public void Excluir(bool possuiEmprestimoAtivo, DateTime agora)
    {
        GarantirNaoExcluido();
        Validacao.GarantirUtc(agora, nameof(agora));
        if (possuiEmprestimoAtivo)
        {
            throw ErrosDominio.LivroComEmprestimoAtivo();
        }

        Excluido = true;
        AtualizadoEm = agora;
    }

    private void AtualizarTextosDeBusca()
    {
        TituloBusca = TextoBusca.Normalizar(Titulo);
        AutorBusca = TextoBusca.Normalizar(Autor);
        CategoriaBusca = TextoBusca.Normalizar(Categoria);
        IsbnBusca = Isbn.Valor;
    }

    private void GarantirNaoExcluido()
    {
        if (Excluido)
        {
            throw ErrosDominio.LivroExcluido();
        }
    }

    private static int ValidarAnoPublicacao(int anoPublicacao, DateTime agora)
    {
        if (anoPublicacao < AnoPublicacaoMinimo || anoPublicacao > agora.Year)
        {
            throw ErrosDominio.AnoPublicacaoInvalido(agora.Year);
        }

        return anoPublicacao;
    }

    private static int ValidarQuantidadeTotal(int quantidadeTotal)
    {
        if (quantidadeTotal <= 0)
        {
            throw ErrosDominio.QuantidadeInvalida();
        }

        return quantidadeTotal;
    }
}
