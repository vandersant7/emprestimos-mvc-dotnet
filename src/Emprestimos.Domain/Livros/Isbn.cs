using Emprestimos.Domain.Comum;

namespace Emprestimos.Domain.Livros;

/// <summary>
/// ISBN normalizado (sem hífens ou espaços) e validado pelo dígito
/// verificador, nos formatos ISBN-10 e ISBN-13.
/// </summary>
public readonly record struct Isbn
{
    private Isbn(string valor) => Valor = valor;

    public string Valor { get; }

    public static Isbn Criar(string? isbn)
    {
        if (!TentarCriar(isbn, out Isbn resultado))
        {
            throw ErrosDominio.IsbnInvalido();
        }

        return resultado;
    }

    public static bool TentarCriar(string? isbn, out Isbn resultado)
    {
        resultado = default;
        if (string.IsNullOrWhiteSpace(isbn))
        {
            return false;
        }

        string normalizado = isbn.Replace("-", string.Empty, StringComparison.Ordinal)
                                 .Replace(" ", string.Empty, StringComparison.Ordinal)
                                 .ToUpperInvariant();

        bool valido = normalizado.Length switch
        {
            10 => ValidarIsbn10(normalizado),
            13 => ValidarIsbn13(normalizado),
            _ => false,
        };

        if (!valido)
        {
            return false;
        }

        resultado = new Isbn(normalizado);
        return true;
    }

    private static bool ValidarIsbn10(string isbn)
    {
        int soma = 0;
        for (int i = 0; i < 10; i++)
        {
            char c = isbn[i];
            int digito;
            if (char.IsAsciiDigit(c))
            {
                digito = c - '0';
            }
            else if (c == 'X' && i == 9)
            {
                digito = 10;
            }
            else
            {
                return false;
            }

            soma += (10 - i) * digito;
        }

        return soma % 11 == 0;
    }

    private static bool ValidarIsbn13(string isbn)
    {
        if (!isbn.StartsWith("978", StringComparison.Ordinal) &&
            !isbn.StartsWith("979", StringComparison.Ordinal))
        {
            return false;
        }

        int soma = 0;
        for (int i = 0; i < 13; i++)
        {
            char c = isbn[i];
            if (!char.IsAsciiDigit(c))
            {
                return false;
            }

            soma += (c - '0') * (i % 2 == 0 ? 1 : 3);
        }

        return soma % 10 == 0;
    }

    public override string ToString() => Valor;
}
