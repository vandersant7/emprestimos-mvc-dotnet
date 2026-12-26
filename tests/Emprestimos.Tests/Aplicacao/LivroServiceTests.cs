using Emprestimos.Application.Abstracoes;
using Emprestimos.Application.Comum;
using Emprestimos.Application.Emprestimos;
using Emprestimos.Application.Livros;
using Emprestimos.Domain.Comum;
using Emprestimos.Domain.Emprestimos;
using Emprestimos.Domain.Livros;

namespace Emprestimos.Tests.Aplicacao;

public sealed class LivroServiceTests
{
    private static readonly DateTime Agora = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    private readonly RepositorioLivrosFalso _livros = new();
    private readonly RepositorioEmprestimosFalso _emprestimos = new();
    private readonly LivroService _servico;

    public LivroServiceTests()
    {
        _servico = new LivroService(
            _livros, _emprestimos, new UnitOfWorkFalso(), new RelogioFalso(Agora));
    }

    private static DadosLivro Dados(
        string isbn = "9788535902778", int quantidade = 2, int ano = 1899) => new(
        "Dom Casmurro", "Machado de Assis", isbn, ano, "Romance", quantidade);

    [Fact]
    public async Task Criar_ComIsbnDuplicado_FalhaComMensagemAmigavel()
    {
        Resultado<Guid> primeiro = await _servico.CriarAsync(Dados(), TestContext.Current.CancellationToken);
        Resultado<Guid> segundo = await _servico.CriarAsync(Dados(), TestContext.Current.CancellationToken);

        Assert.True(primeiro.Sucesso);
        Assert.True(segundo.Falha);
        Assert.Equal(LivroService.CodigoIsbnDuplicado, segundo.Erro!.Codigo);
        Assert.Contains("ISBN", segundo.Erro.Mensagem);
    }

    [Fact]
    public async Task Criar_ComIsbnInvalido_Falha()
    {
        Resultado<Guid> resultado = await _servico.CriarAsync(Dados(isbn: "9788535902770"), TestContext.Current.CancellationToken);

        Assert.True(resultado.Falha);
        Assert.Equal("isbn_invalido", resultado.Erro!.Codigo);
    }

    [Fact]
    public async Task Editar_QuantidadeAbaixoDosEmprestados_FalhaEPreservaDisponibilidade()
    {
        Livro livro = Livro.Criar(
            "Dom Casmurro", "Machado de Assis", "9788535902778", 1899, "Romance", 2, Agora);
        _livros.Adicionar(livro);
        Emprestimo.Criar(livro, "leitor-1", Agora);
        Emprestimo.Criar(livro, "leitor-2", Agora);

        Resultado resultado = await _servico.EditarAsync(livro.Id, Dados(quantidade: 1), TestContext.Current.CancellationToken);

        Assert.True(resultado.Falha);
        Assert.Equal("quantidade_abaixo_dos_emprestados", resultado.Erro!.Codigo);
        Assert.Equal(0, livro.QuantidadeDisponivel);
        Assert.Equal(2, livro.QuantidadeTotal);
    }

    [Fact]
    public async Task Editar_AumentandoQuantidade_PreservaEmprestadosESalvaAno()
    {
        Livro livro = Livro.Criar(
            "Dom Casmurro", "Machado de Assis", "9788535902778", 1899, "Romance", 2, Agora);
        _livros.Adicionar(livro);
        Emprestimo.Criar(livro, "leitor-1", Agora);

        Resultado resultado = await _servico.EditarAsync(
            livro.Id, Dados(quantidade: 5, ano: 1900), TestContext.Current.CancellationToken);

        Assert.True(resultado.Sucesso);
        Assert.Equal(1900, livro.AnoPublicacao);
        Assert.Equal(4, livro.QuantidadeDisponivel);
    }

    [Fact]
    public async Task Excluir_ComEmprestimoAtivo_Falha()
    {
        Livro livro = Livro.Criar(
            "Dom Casmurro", "Machado de Assis", "9788535902778", 1899, "Romance", 1, Agora);
        _livros.Adicionar(livro);
        _emprestimos.Adicionar(Emprestimo.Criar(livro, "leitor-1", Agora));

        Resultado resultado = await _servico.ExcluirAsync(livro.Id, TestContext.Current.CancellationToken);

        Assert.True(resultado.Falha);
        Assert.Equal("livro_com_emprestimo_ativo", resultado.Erro!.Codigo);
        Assert.False(livro.Excluido);
    }

    [Fact]
    public async Task Detalhes_LivroExcluido_NaoEncontrado()
    {
        Livro livro = Livro.Criar(
            "Dom Casmurro", "Machado de Assis", "9788535902778", 1899, "Romance", 1, Agora);
        _livros.Adicionar(livro);
        await _servico.ExcluirAsync(livro.Id, TestContext.Current.CancellationToken);

        Resultado<LivroDetalhesDto> resultado =
            await _servico.ObterDetalhesAsync(livro.Id, incluirHistorico: false, TestContext.Current.CancellationToken);

        Assert.True(resultado.Falha);
        Assert.Equal(LivroService.CodigoNaoEncontrado, resultado.Erro!.Codigo);
    }

    [Theory]
    [InlineData("Memórias Póstumas", "memorias postumas")]
    [InlineData("AÇÃO e Reação", "acao e reacao")]
    [InlineData("  José   ", "jose")]
    [InlineData(null, "")]
    public void TextoBusca_NormalizaAcentoECaixa(string? entrada, string esperado) =>
        Assert.Equal(esperado, TextoBusca.Normalizar(entrada));

    private sealed class RelogioFalso(DateTime agora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(agora);
    }

    private sealed class UnitOfWorkFalso : IUnitOfWork
    {
        public Task<int> SalvarAlteracoesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(1);
    }

    private sealed class RepositorioLivrosFalso : ILivroRepository
    {
        private readonly List<Livro> _livros = [];

        public Task<Livro?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_livros.FirstOrDefault(l => l.Id == id));

        public Task<bool> ExisteIsbnAsync(
            Isbn isbn, Guid? ignorarLivroId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(_livros.Any(l =>
                !l.Excluido && l.Isbn == isbn && l.Id != ignorarLivroId));

        public Task<(IReadOnlyList<Livro> Itens, int Total)> ListarCatalogoAsync(
            FiltroCatalogo filtro, CancellationToken cancellationToken = default)
        {
            List<Livro> itens = _livros.Where(l => !l.Excluido).ToList();
            return Task.FromResult(((IReadOnlyList<Livro>)itens, itens.Count));
        }

        public Task<IReadOnlyList<string>> ListarCategoriasAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult((IReadOnlyList<string>)_livros
                .Where(l => !l.Excluido).Select(l => l.Categoria).Distinct().ToList());

        public void Adicionar(Livro livro) => _livros.Add(livro);
    }

    private sealed class RepositorioEmprestimosFalso : IEmprestimoRepository
    {
        private readonly List<Emprestimo> _emprestimos = [];

        public Task<Emprestimo?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_emprestimos.FirstOrDefault(e => e.Id == id));

        public Task<IReadOnlyList<Emprestimo>> ListarAtivosDoLeitorAsync(
            string leitorId, CancellationToken cancellationToken = default) =>
            Task.FromResult((IReadOnlyList<Emprestimo>)_emprestimos
                .Where(e => e.LeitorId == leitorId && e.EstaAtivo).ToList());

        public Task<int> ContarAtivosDoLeitorAsync(
            string leitorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_emprestimos.Count(e => e.LeitorId == leitorId && e.EstaAtivo));

        public Task<bool> LeitorPossuiAtrasoAsync(
            string leitorId, DateTime agora, CancellationToken cancellationToken = default) =>
            Task.FromResult(_emprestimos.Any(
                e => e.LeitorId == leitorId && e.EstaAtrasado(agora)));

        public Task<bool> LivroPossuiEmprestimoAtivoAsync(
            Guid livroId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_emprestimos.Any(e => e.LivroId == livroId && e.EstaAtivo));

        public Task<IReadOnlyList<HistoricoEmprestimoDto>> ListarHistoricoDoLivroAsync(
            Guid livroId, DateTime agora, CancellationToken cancellationToken = default) =>
            Task.FromResult((IReadOnlyList<HistoricoEmprestimoDto>)[]);

        public Task<EmprestimoDto?> ObterDetalhesAsync(
            Guid id, DateTime agora, CancellationToken cancellationToken = default) =>
            Task.FromResult<EmprestimoDto?>(null);

        public Task<IReadOnlyList<EmprestimoDto>> ListarDoLeitorAsync(
            string leitorId, DateTime agora, CancellationToken cancellationToken = default) =>
            Task.FromResult((IReadOnlyList<EmprestimoDto>)[]);

        public Task<IReadOnlyList<EmprestimoDto>> ListarGerencialAsync(
            SituacaoEmprestimo situacao, DateTime agora,
            CancellationToken cancellationToken = default) =>
            Task.FromResult((IReadOnlyList<EmprestimoDto>)[]);

        public void Adicionar(Emprestimo emprestimo) => _emprestimos.Add(emprestimo);
    }
}
