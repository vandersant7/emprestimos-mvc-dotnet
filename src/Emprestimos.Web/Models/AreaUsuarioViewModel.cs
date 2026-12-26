namespace Emprestimos.Web.Models;

/// <summary>Dados exibidos nas áreas protegidas provisórias (Admin/Minha área).</summary>
public sealed class AreaUsuarioViewModel
{
    public required string Nome { get; init; }
    public required IReadOnlyCollection<string> Papeis { get; init; }
}
