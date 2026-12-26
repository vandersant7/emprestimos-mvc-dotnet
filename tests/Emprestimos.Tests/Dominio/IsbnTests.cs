using Emprestimos.Domain.Comum;
using Emprestimos.Domain.Livros;

namespace Emprestimos.Tests.Dominio;

public sealed class IsbnTests
{
    [Theory]
    [InlineData("978-0-13-235088-4", "9780132350884")]
    [InlineData("9780132350884", "9780132350884")]
    [InlineData("0-13-235088-2", "0132350882")]
    [InlineData("85-359-0277-5", "8535902775")]
    public void Criar_ComIsbnValido_Normaliza(string entrada, string esperado)
    {
        Isbn isbn = Isbn.Criar(entrada);

        Assert.Equal(esperado, isbn.Valor);
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("9780132350885")] // dígito verificador errado
    [InlineData("0132350883")]    // dígito verificador errado
    [InlineData("1110132350884")] // ISBN-13 fora dos prefixos 978/979
    [InlineData("97801323508A4")]
    public void Criar_ComIsbnInvalido_LancaErroDeDominio(string entrada)
    {
        DominioException ex = Assert.Throws<DominioException>(() => Isbn.Criar(entrada));

        Assert.Equal("isbn_invalido", ex.Erro.Codigo);
    }
}
