using System.ComponentModel.DataAnnotations;
using Emprestimos.Application.Livros;

namespace Emprestimos.Web.Models.Livros;

/// <summary>Formulário de criar/editar livro (somente Admin).</summary>
public sealed class LivroFormularioViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Informe o título.")]
    [StringLength(300, ErrorMessage = "O título deve ter no máximo 300 caracteres.")]
    [Display(Name = "Título")]
    public string Titulo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o autor.")]
    [StringLength(200, ErrorMessage = "O autor deve ter no máximo 200 caracteres.")]
    [Display(Name = "Autor")]
    public string Autor { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o ISBN.")]
    [StringLength(20, ErrorMessage = "O ISBN deve ter no máximo 20 caracteres.")]
    [Display(Name = "ISBN")]
    public string Isbn { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o ano de publicação.")]
    [Range(1500, 2100, ErrorMessage = "Informe um ano de publicação válido.")]
    [Display(Name = "Ano de publicação")]
    public int AnoPublicacao { get; set; }

    [Required(ErrorMessage = "Informe a categoria.")]
    [StringLength(100, ErrorMessage = "A categoria deve ter no máximo 100 caracteres.")]
    [Display(Name = "Categoria")]
    public string Categoria { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a quantidade de exemplares.")]
    [Range(1, 10000, ErrorMessage = "A quantidade deve ser maior que zero.")]
    [Display(Name = "Quantidade de exemplares")]
    public int QuantidadeTotal { get; set; } = 1;

    public DadosLivro ParaDados() => new(
        Titulo, Autor, Isbn, AnoPublicacao, Categoria, QuantidadeTotal);

    public static LivroFormularioViewModel De(LivroDetalhesDto livro) => new()
    {
        Id = livro.Id,
        Titulo = livro.Titulo,
        Autor = livro.Autor,
        Isbn = livro.Isbn,
        AnoPublicacao = livro.AnoPublicacao,
        Categoria = livro.Categoria,
        QuantidadeTotal = livro.QuantidadeTotal,
    };
}
