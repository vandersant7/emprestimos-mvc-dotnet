using Emprestimos.Application.Abstracoes;
using Emprestimos.Application.Comum;
using Emprestimos.Application.Emprestimos;
using Emprestimos.Application.Livros;
using Emprestimos.Domain.Emprestimos;
using Emprestimos.Domain.Livros;

namespace Emprestimos.Tests.Aplicacao;

/// <summary>
/// Regras de empréstimo com relógio falso: prazo, renovação, bloqueio por
/// atraso, limite de ativos, indisponibilidade, devolução dupla e
/// concorrência pelo último exemplar.
/// </summary>
public sealed class EmprestimoServiceTests
{
    private static readonly DateTime Inicio = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
    private static int _sequenciaIsbn;

    private readonly RepositorioLivrosFalso _livros = new();
    private readonly RepositorioEmprestimosFalso _emprestimos = new();
    private readonly RepositorioLeitoresFalso _leitores = new();
    private readonly UsuarioAtualFalso _usuario = new() { Id = "leitor-1" };
    private readonly UnitOfWorkFalso _unitOfWork = new();
    private readonly RelogioFalso _relogio = new(Inicio);
    private readonly EmprestimoService _servico;

    public EmprestimoServiceTests()
    {
        _leitores.Adicionar("leitor-1", "Leitor Um");
        _leitores.Adicionar("leitor-2", "Leitor Dois");
        _servico = new EmprestimoService(
            _livros, _emprestimos, _leitores, _usuario, _unitOfWork, _relogio);
    }

    private Livro NovoLivro(int quantidade = 1)
    {
        string base12 = $"978{Interlocked.Increment(ref _sequenciaIsbn):D9}";
        int soma = 0;
        for (int i = 0; i < 12; i++)
        {
            soma += (base12[i] - '0') * (i % 2 == 0 ? 1 : 3);
        }

        string isbn = base12 + ((10 - soma % 10) % 10);
        Livro livro = Livro.Criar(
            "Livro Teste", "Autor Teste", isbn, 2000, "Teste", quantidade, Inicio);
        _livros.Adicionar(livro);
        return livro;
    }

    private async Task<Guid> EmprestarOkAsync(Livro livro, string? destino = null)
    {
        Resultado<Guid> resultado = await _servico.EmprestarAsync(
            livro.Id, destino, TestContext.Current.CancellationToken);
        Assert.True(resultado.Sucesso, resultado.Erro?.Mensagem);
        return resultado.Valor;
    }

    [Fact]
    public async Task Emprestar_DefinePrazoDe14DiasEDaBaixaNoExemplar()
    {
        Livro livro = NovoLivro(quantidade: 2);

        Guid id = await EmprestarOkAsync(livro);

        Emprestimo emprestimo = _emprestimos.Todos.Single(e => e.Id == id);
        Assert.Equal(Inicio, emprestimo.DataEmprestimo);
        Assert.Equal(Inicio.AddDays(14), emprestimo.DataPrevistaDevolucao);
        Assert.Equal(1, livro.QuantidadeDisponivel);
    }

    [Fact]
    public async Task Emprestar_LivroInexistenteOuExcluido_Falha()
    {
        Resultado<Guid> inexistente = await _servico.EmprestarAsync(
            Guid.NewGuid(), null, TestContext.Current.CancellationToken);
        Assert.Equal(EmprestimoService.CodigoLivroNaoEncontrado, inexistente.Erro!.Codigo);

        Livro livro = NovoLivro();
        livro.Excluir(possuiEmprestimoAtivo: false, Inicio);
        Resultado<Guid> excluido = await _servico.EmprestarAsync(
            livro.Id, null, TestContext.Current.CancellationToken);
        Assert.Equal(EmprestimoService.CodigoLivroNaoEncontrado, excluido.Erro!.Codigo);
    }

    [Fact]
    public async Task Emprestar_SemExemplarDisponivel_Falha()
    {
        Livro livro = NovoLivro(quantidade: 1);
        await EmprestarOkAsync(livro);

        _usuario.Id = "leitor-2";
        Resultado<Guid> resultado = await _servico.EmprestarAsync(
            livro.Id, null, TestContext.Current.CancellationToken);

        Assert.True(resultado.Falha);
        Assert.Equal("sem_exemplares_disponiveis", resultado.Erro!.Codigo);
        Assert.Equal(0, livro.QuantidadeDisponivel);
    }

    [Fact]
    public async Task Emprestar_ComAtraso_BloqueiaNovoEmprestimo()
    {
        Livro primeiro = NovoLivro();
        await EmprestarOkAsync(primeiro);
        _relogio.AvancarDias(15); // passou do prazo de 14 dias

        Livro segundo = NovoLivro();
        Resultado<Guid> resultado = await _servico.EmprestarAsync(
            segundo.Id, null, TestContext.Current.CancellationToken);

        Assert.True(resultado.Falha);
        Assert.Equal(EmprestimoService.CodigoLeitorComAtraso, resultado.Erro!.Codigo);
        Assert.Equal(1, segundo.QuantidadeDisponivel);
    }

    [Fact]
    public async Task Emprestar_NoLimiteDeTresAtivos_Falha()
    {
        for (int i = 0; i < RegrasEmprestimo.LimiteAtivosPorLeitor; i++)
        {
            await EmprestarOkAsync(NovoLivro());
        }

        Resultado<Guid> resultado = await _servico.EmprestarAsync(
            NovoLivro().Id, null, TestContext.Current.CancellationToken);

        Assert.True(resultado.Falha);
        Assert.Equal(EmprestimoService.CodigoLimiteAtivos, resultado.Erro!.Codigo);
    }

    [Fact]
    public async Task Emprestar_LeitorParaOutro_Falha_AdminParaLeitor_Ok()
    {
        Livro livro = NovoLivro(quantidade: 2);

        Resultado<Guid> leitorParaOutro = await _servico.EmprestarAsync(
            livro.Id, "leitor-2", TestContext.Current.CancellationToken);
        Assert.Equal(EmprestimoService.CodigoAcessoNegado, leitorParaOutro.Erro!.Codigo);

        _usuario.Id = "admin-1";
        _usuario.EhAdmin = true;
        Guid id = await EmprestarOkAsync(livro, destino: "leitor-2");
        Assert.Equal("leitor-2", _emprestimos.Todos.Single(e => e.Id == id).LeitorId);

        Resultado<Guid> destinoInvalido = await _servico.EmprestarAsync(
            livro.Id, "ninguem", TestContext.Current.CancellationToken);
        Assert.Equal(EmprestimoService.CodigoLeitorInvalido, destinoInvalido.Erro!.Codigo);
    }

    [Fact]
    public async Task Emprestar_ConflitoDeConcorrencia_MensagemDoUltimoExemplar()
    {
        Livro livro = NovoLivro(quantidade: 1);
        _unitOfWork.FalharComConcorrencia = true;

        Resultado<Guid> resultado = await _servico.EmprestarAsync(
            livro.Id, null, TestContext.Current.CancellationToken);

        Assert.True(resultado.Falha);
        Assert.Contains("último exemplar acabou de ser emprestado", resultado.Erro!.Mensagem);
    }

    [Fact]
    public async Task Renovar_EstendePrazoEm14Dias_UmaUnicaVez()
    {
        Guid id = await EmprestarOkAsync(NovoLivro());
        _relogio.AvancarDias(10);

        Resultado renovado = await _servico.RenovarAsync(
            id, TestContext.Current.CancellationToken);
        Assert.True(renovado.Sucesso);
        Emprestimo emprestimo = _emprestimos.Todos.Single(e => e.Id == id);
        Assert.Equal(Inicio.AddDays(28), emprestimo.DataPrevistaDevolucao);
        Assert.Equal(1, emprestimo.RenovacoesUtilizadas);

        Resultado segunda = await _servico.RenovarAsync(
            id, TestContext.Current.CancellationToken);
        Assert.True(segunda.Falha);
        Assert.Equal("renovacao_nao_permitida", segunda.Erro!.Codigo);
    }

    [Fact]
    public async Task Renovar_Atrasado_Falha()
    {
        Guid id = await EmprestarOkAsync(NovoLivro());
        _relogio.AvancarDias(15);

        Resultado resultado = await _servico.RenovarAsync(
            id, TestContext.Current.CancellationToken);

        Assert.True(resultado.Falha);
        Assert.Contains("atrasado", resultado.Erro!.Mensagem);
    }

    [Fact]
    public async Task Renovar_EmprestimoAlheio_NaoEncontrado()
    {
        Guid id = await EmprestarOkAsync(NovoLivro());

        _usuario.Id = "leitor-2";
        Resultado resultado = await _servico.RenovarAsync(
            id, TestContext.Current.CancellationToken);
        Assert.Equal(EmprestimoService.CodigoNaoEncontrado, resultado.Erro!.Codigo);

        Resultado<EmprestimoDto> detalhes = await _servico.ObterDetalhesAsync(
            id, TestContext.Current.CancellationToken);
        Assert.Equal(EmprestimoService.CodigoNaoEncontrado, detalhes.Erro!.Codigo);
    }

    [Fact]
    public async Task Devolver_AdminRegistraERestauraDisponibilidade_SegundaVezAvisaSemEfeito()
    {
        Livro livro = NovoLivro(quantidade: 1);
        Guid id = await EmprestarOkAsync(livro);
        Assert.Equal(0, livro.QuantidadeDisponivel);

        // Leitor não registra a própria devolução.
        Resultado peloLeitor = await _servico.DevolverAsync(
            id, TestContext.Current.CancellationToken);
        Assert.Equal(EmprestimoService.CodigoAcessoNegado, peloLeitor.Erro!.Codigo);

        _usuario.Id = "admin-1";
        _usuario.EhAdmin = true;
        _relogio.AvancarDias(5);
        Resultado devolvido = await _servico.DevolverAsync(
            id, TestContext.Current.CancellationToken);
        Assert.True(devolvido.Sucesso);
        Assert.Equal(1, livro.QuantidadeDisponivel);
        Assert.Equal(
            Inicio.AddDays(5),
            _emprestimos.Todos.Single(e => e.Id == id).DataDevolucao);

        Resultado segunda = await _servico.DevolverAsync(
            id, TestContext.Current.CancellationToken);
        Assert.True(segunda.Falha);
        Assert.Equal("emprestimo_ja_devolvido", segunda.Erro!.Codigo);
        Assert.Equal(1, livro.QuantidadeDisponivel);
    }

    [Fact]
    public async Task ListarMeus_SeparaAtivosEHistoricoComAtrasoCalculado()
    {
        Guid ativo = await EmprestarOkAsync(NovoLivro());
        Guid devolvido = await EmprestarOkAsync(NovoLivro());
        _usuario.Id = "admin-1";
        _usuario.EhAdmin = true;
        await _servico.DevolverAsync(devolvido, TestContext.Current.CancellationToken);

        _usuario.Id = "leitor-1";
        _usuario.EhAdmin = false;
        _relogio.AvancarDias(16);
        MeusEmprestimosDto meus = await _servico.ListarMeusAsync(
            TestContext.Current.CancellationToken);

        Assert.Single(meus.Ativos);
        Assert.Equal(ativo, meus.Ativos[0].Id);
        Assert.True(meus.Ativos[0].Atrasado);
        Assert.Equal(2, meus.Ativos[0].DiasDeAtraso);
        Assert.True(meus.PossuiAtraso);
        Assert.Single(meus.Historico);
        Assert.Equal(devolvido, meus.Historico[0].Id);
    }

    private sealed class RelogioFalso(DateTime agora) : TimeProvider
    {
        private DateTime _agora = agora;

        public override DateTimeOffset GetUtcNow() => new(_agora);

        public void AvancarDias(int dias) => _agora = _agora.AddDays(dias);
    }

    private sealed class UsuarioAtualFalso : IUsuarioAtual
    {
        public bool Autenticado => Id is not null;
        public string? Id { get; set; }
        public string? Nome => "Usuário Teste";
        public IReadOnlyCollection<string> Papeis =>
            EhAdmin
                ? [Application.Abstracoes.Papeis.Admin]
                : [Application.Abstracoes.Papeis.Leitor];
        public bool EhAdmin { get; set; }
    }

    private sealed class UnitOfWorkFalso : IUnitOfWork
    {
        public bool FalharComConcorrencia { get; set; }

        public Task<int> SalvarAlteracoesAsync(CancellationToken cancellationToken = default) =>
            FalharComConcorrencia
                ? throw new ConflitoConcorrenciaException("conflito simulado")
                : Task.FromResult(1);
    }

    private sealed class RepositorioLeitoresFalso : ILeitorRepository
    {
        private readonly List<LeitorOpcaoDto> _leitores = [];

        public void Adicionar(string id, string nome) =>
            _leitores.Add(new LeitorOpcaoDto(id, nome, $"{id}@teste.local"));

        public Task<IReadOnlyList<LeitorOpcaoDto>> ListarLeitoresAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult((IReadOnlyList<LeitorOpcaoDto>)_leitores);

        public Task<bool> EhLeitorAsync(
            string usuarioId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_leitores.Any(l => l.Id == usuarioId));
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
            Task.FromResult((IReadOnlyList<string>)[]);

        public void Adicionar(Livro livro) => _livros.Add(livro);
    }

    private sealed class RepositorioEmprestimosFalso : IEmprestimoRepository
    {
        private readonly List<Emprestimo> _emprestimos = [];

        public IReadOnlyList<Emprestimo> Todos => _emprestimos;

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
            Task.FromResult(_emprestimos
                .Where(e => e.Id == id)
                .Select(e => ParaDto(e, agora))
                .FirstOrDefault());

        public Task<IReadOnlyList<EmprestimoDto>> ListarDoLeitorAsync(
            string leitorId, DateTime agora, CancellationToken cancellationToken = default) =>
            Task.FromResult((IReadOnlyList<EmprestimoDto>)_emprestimos
                .Where(e => e.LeitorId == leitorId)
                .Select(e => ParaDto(e, agora))
                .ToList());

        public Task<IReadOnlyList<EmprestimoDto>> ListarGerencialAsync(
            SituacaoEmprestimo situacao, DateTime agora,
            CancellationToken cancellationToken = default) =>
            Task.FromResult((IReadOnlyList<EmprestimoDto>)_emprestimos
                .Select(e => ParaDto(e, agora))
                .ToList());

        public void Adicionar(Emprestimo emprestimo) => _emprestimos.Add(emprestimo);

        private static EmprestimoDto ParaDto(Emprestimo e, DateTime agora) => new(
            e.Id, e.LivroId, "Livro Teste", "Autor Teste", e.LeitorId, "Leitor Teste",
            e.DataEmprestimo, e.DataPrevistaDevolucao, e.DataDevolucao,
            e.RenovacoesUtilizadas, e.EstaAtivo, e.EstaAtrasado(agora),
            e.DiasDeAtraso(agora), 0);
    }
}
