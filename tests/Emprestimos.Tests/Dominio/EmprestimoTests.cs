using Emprestimos.Domain.Comum;
using Emprestimos.Domain.Emprestimos;
using Emprestimos.Domain.Livros;

namespace Emprestimos.Tests.Dominio;

public sealed class EmprestimoTests
{
    private static readonly DateTime Agora = new(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc);

    private static Livro CriarLivro(int quantidadeTotal = 2) =>
        Livro.Criar(
            "Clean Code", "Robert C. Martin", "9780132350884",
            2008, "Programação", quantidadeTotal, Agora);

    [Fact]
    public void Criar_DefinePrazoDe14DiasEDaBaixaNoExemplar()
    {
        Livro livro = CriarLivro();

        Emprestimo emprestimo = Emprestimo.Criar(livro, "leitor-1", Agora);

        Assert.Equal(StatusEmprestimo.Ativo, emprestimo.Status);
        Assert.Equal(Agora, emprestimo.DataEmprestimo);
        Assert.Equal(Agora.AddDays(14), emprestimo.DataPrevistaDevolucao);
        Assert.Null(emprestimo.DataDevolucao);
        Assert.Equal(1, livro.QuantidadeDisponivel);
    }

    [Fact]
    public void EstaAtrasado_DepoisDoPrazo_RetornaVerdadeiro()
    {
        Emprestimo emprestimo = Emprestimo.Criar(CriarLivro(), "leitor-1", Agora);

        Assert.False(emprestimo.EstaAtrasado(Agora.AddDays(14)));
        Assert.True(emprestimo.EstaAtrasado(Agora.AddDays(15)));
        Assert.Equal(1, emprestimo.DiasDeAtraso(Agora.AddDays(15)));
    }

    [Fact]
    public void Renovar_UmaVez_EstendePrazoEm14Dias()
    {
        Emprestimo emprestimo = Emprestimo.Criar(CriarLivro(), "leitor-1", Agora);

        emprestimo.Renovar(Agora.AddDays(10));

        Assert.Equal(Agora.AddDays(28), emprestimo.DataPrevistaDevolucao);
        Assert.Equal(1, emprestimo.RenovacoesUtilizadas);
    }

    [Fact]
    public void Renovar_SegundaVez_LancaErro()
    {
        Emprestimo emprestimo = Emprestimo.Criar(CriarLivro(), "leitor-1", Agora);
        emprestimo.Renovar(Agora.AddDays(1));

        DominioException ex = Assert.Throws<DominioException>(
            () => emprestimo.Renovar(Agora.AddDays(2)));

        Assert.Equal("renovacao_nao_permitida", ex.Erro.Codigo);
    }

    [Fact]
    public void Renovar_Atrasado_LancaErro()
    {
        Emprestimo emprestimo = Emprestimo.Criar(CriarLivro(), "leitor-1", Agora);

        DominioException ex = Assert.Throws<DominioException>(
            () => emprestimo.Renovar(Agora.AddDays(20)));

        Assert.Equal("renovacao_nao_permitida", ex.Erro.Codigo);
    }

    [Fact]
    public void Devolver_FechaEmprestimoEDevolveExemplar()
    {
        Livro livro = CriarLivro();
        Emprestimo emprestimo = Emprestimo.Criar(livro, "leitor-1", Agora);
        DateTime devolucao = Agora.AddDays(5);

        emprestimo.Devolver(livro, devolucao);

        Assert.Equal(StatusEmprestimo.Devolvido, emprestimo.Status);
        Assert.Equal(devolucao, emprestimo.DataDevolucao);
        Assert.Equal(2, livro.QuantidadeDisponivel);
        Assert.False(emprestimo.EstaAtrasado(Agora.AddDays(60)));
    }

    [Fact]
    public void Devolver_DuasVezes_LancaErroSemAlterarDisponibilidade()
    {
        Livro livro = CriarLivro();
        Emprestimo emprestimo = Emprestimo.Criar(livro, "leitor-1", Agora);
        emprestimo.Devolver(livro, Agora.AddDays(1));

        DominioException ex = Assert.Throws<DominioException>(
            () => emprestimo.Devolver(livro, Agora.AddDays(2)));

        Assert.Equal("emprestimo_ja_devolvido", ex.Erro.Codigo);
        Assert.Equal(2, livro.QuantidadeDisponivel);
    }

    [Fact]
    public void Devolver_ComLivroDivergente_LancaErro()
    {
        Livro livro = CriarLivro();
        Livro outroLivro = CriarLivro();
        Emprestimo emprestimo = Emprestimo.Criar(livro, "leitor-1", Agora);

        DominioException ex = Assert.Throws<DominioException>(
            () => emprestimo.Devolver(outroLivro, Agora.AddDays(1)));

        Assert.Equal("livro_divergente", ex.Erro.Codigo);
    }

    [Fact]
    public void Regras_ValoresAprovados()
    {
        Assert.Equal(14, RegrasEmprestimo.PrazoDias);
        Assert.Equal(1, RegrasEmprestimo.MaximoRenovacoes);
        Assert.Equal(3, RegrasEmprestimo.LimiteAtivosPorLeitor);
    }
}
