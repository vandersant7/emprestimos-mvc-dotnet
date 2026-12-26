using Emprestimos.Domain.Comum;
using Emprestimos.Domain.Emprestimos;
using Emprestimos.Domain.Livros;

namespace Emprestimos.Tests.Dominio;

public sealed class LivroTests
{
    private static readonly DateTime Agora = new(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc);

    private static Livro CriarLivro(int quantidadeTotal = 3, int anoPublicacao = 2008) =>
        Livro.Criar(
            "Clean Code", "Robert C. Martin", "978-0-13-235088-4",
            anoPublicacao, "Programação", quantidadeTotal, Agora);

    [Fact]
    public void Criar_SalvaAnoPublicacaoEDisponibilidadeIgualAoTotal()
    {
        Livro livro = CriarLivro();

        // Regressão: o código antigo validava o ano, mas nunca o atribuía.
        Assert.Equal(2008, livro.AnoPublicacao);
        Assert.Equal(3, livro.QuantidadeTotal);
        Assert.Equal(3, livro.QuantidadeDisponivel);
        Assert.False(livro.Excluido);
    }

    [Theory]
    [InlineData(1499)]
    [InlineData(2027)]
    public void Criar_ComAnoForaDoIntervalo_LancaErro(int ano)
    {
        DominioException ex = Assert.Throws<DominioException>(() => CriarLivro(anoPublicacao: ano));

        Assert.Equal("ano_publicacao_invalido", ex.Erro.Codigo);
    }

    [Fact]
    public void Criar_ComQuantidadeZero_LancaErro()
    {
        DominioException ex = Assert.Throws<DominioException>(() => CriarLivro(quantidadeTotal: 0));

        Assert.Equal("quantidade_invalida", ex.Erro.Codigo);
    }

    [Fact]
    public void Criar_ComTituloVazio_LancaErro()
    {
        Assert.Throws<DominioException>(() => Livro.Criar(
            " ", "Autor", "9780132350884", 2008, "Programação", 1, Agora));
    }

    [Fact]
    public void AlterarQuantidadeTotal_PreservaEmprestadosENaoResetaDisponibilidade()
    {
        Livro livro = CriarLivro(quantidadeTotal: 3);
        _ = Emprestimo.Criar(livro, "leitor-1", Agora);
        Assert.Equal(2, livro.QuantidadeDisponivel);

        livro.AlterarQuantidadeTotal(5, Agora);

        // Regressão: o código antigo resetava a disponibilidade para o total.
        Assert.Equal(5, livro.QuantidadeTotal);
        Assert.Equal(4, livro.QuantidadeDisponivel);
        Assert.Equal(1, livro.QuantidadeEmprestada);
    }

    [Fact]
    public void AlterarQuantidadeTotal_AbaixoDosEmprestados_LancaErro()
    {
        Livro livro = CriarLivro(quantidadeTotal: 2);
        _ = Emprestimo.Criar(livro, "leitor-1", Agora);
        _ = Emprestimo.Criar(livro, "leitor-2", Agora);

        DominioException ex = Assert.Throws<DominioException>(
            () => livro.AlterarQuantidadeTotal(1, Agora));

        Assert.Equal("quantidade_abaixo_dos_emprestados", ex.Erro.Codigo);
    }

    [Fact]
    public void Emprestar_SemExemplaresDisponiveis_LancaErro()
    {
        Livro livro = CriarLivro(quantidadeTotal: 1);
        _ = Emprestimo.Criar(livro, "leitor-1", Agora);

        DominioException ex = Assert.Throws<DominioException>(
            () => Emprestimo.Criar(livro, "leitor-2", Agora));

        Assert.Equal("sem_exemplares_disponiveis", ex.Erro.Codigo);
        Assert.Equal(0, livro.QuantidadeDisponivel);
    }

    [Fact]
    public void Excluir_ComEmprestimoAtivo_LancaErro()
    {
        Livro livro = CriarLivro();

        DominioException ex = Assert.Throws<DominioException>(
            () => livro.Excluir(possuiEmprestimoAtivo: true, Agora));

        Assert.Equal("livro_com_emprestimo_ativo", ex.Erro.Codigo);
        Assert.False(livro.Excluido);
    }

    [Fact]
    public void Excluir_SemEmprestimoAtivo_MarcaExcluidoEImpedeEmprestimo()
    {
        Livro livro = CriarLivro();

        livro.Excluir(possuiEmprestimoAtivo: false, Agora);

        Assert.True(livro.Excluido);
        Assert.False(livro.TemExemplarDisponivel);
        Assert.Throws<DominioException>(() => Emprestimo.Criar(livro, "leitor-1", Agora));
    }

    [Fact]
    public void AtualizarDados_AlteraCamposESalvaAno()
    {
        Livro livro = CriarLivro();

        livro.AtualizarDados(
            "Clean Code (edição revisada)", "Robert C. Martin",
            "9780132350884", 2009, "Engenharia de Software", Agora);

        Assert.Equal("Clean Code (edição revisada)", livro.Titulo);
        Assert.Equal(2009, livro.AnoPublicacao);
        Assert.Equal("Engenharia de Software", livro.Categoria);
    }
}
