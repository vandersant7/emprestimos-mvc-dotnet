using System.Globalization;
using System.Text;

namespace Emprestimos.Domain.Comum;

/// <summary>
/// Normalização para busca: minúsculas e sem acentos, para "casmurro",
/// "CASMURRO" e "casmurro" com acento encontrarem o mesmo livro. As colunas
/// normalizadas são mantidas pela entidade, o que dispensa a extensão
/// unaccent do PostgreSQL e mantém a busca testável em qualquer banco.
/// </summary>
public static class TextoBusca
{
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        string decomposto = texto.Trim().Normalize(NormalizationForm.FormD);
        var resultado = new StringBuilder(decomposto.Length);
        foreach (char caractere in decomposto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
            {
                resultado.Append(char.ToLowerInvariant(caractere));
            }
        }

        return resultado.ToString().Normalize(NormalizationForm.FormC);
    }
}
