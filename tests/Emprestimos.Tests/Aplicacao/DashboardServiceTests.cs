using Emprestimos.Application.Abstracoes;
using Emprestimos.Application.Dashboard;
using Emprestimos.Application.Emprestimos;
using Emprestimos.Application.Livros;

namespace Emprestimos.Tests.Aplicacao;

/// <summary>
/// Dashboard e resumo do leitor com relógio falso: janela de vencimento de
/// 3 dias, listas curtas e isolamento dos dados do próprio leitor.
/// </summary>
public sealed class DashboardServiceTests
{
    private static readonly DateTime Inicio = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    private readonly RepositorioDashboardFalso _dashboard = new();
    private readonly RepositorioEmprestimosFalso _emprestimos = new();
    private readonly UsuarioAtualFalso _usuario = new() { Id = "leitor-1" };
    private readonly DashboardService _servico;

    public DashboardServiceTests()
    {
        _servico = new DashboardService(
            _dashboard, _emprestimos, _usuario, new RelogioFalso(Inicio));
    }

    private static EmprestimoDto Emprestimo(
        string titulo, DateTime prevista, bool ativo = true, string leitorId = "leitor-1")
    {
        bool atrasado = ativo && prevista < Inicio;
        return new EmprestimoDto(
            Guid.NewGuid(), Guid.NewGuid(), titulo, "Autor Teste", leitorId, "Leitor Teste",
            prevista.AddDays(-14), prevista, ativo ? null : prevista.AddDays(-1),
            0, ativo, atrasado,
            atrasado ? (int)Math.Ceiling((Inicio - prevista).TotalDays) : 0,
            ativo && !atrasado ? (int)Math.Ceiling((prevista - Inicio).TotalDays) : 0);
    }

    [Fact]
    public async Task DashboardAdmin_UsaJanelaDeTresDiasEListasCurtas()
    {
        _dashboard.Indicadores = new IndicadoresDashboard(8, 19, 16, 3, 1, 1, 1);
        _dashboard.Atrasados = [Emprestimo("1984", Inicio.AddDays(-6))];
        _dashboard.Vencimentos = [Emprestimo("O Hobbit", Inicio.AddDays(2))];
        _dashboard.MaisEmprestados =
            [new LivroMaisEmprestadoDto(Guid.NewGuid(), "1984", "George Orwell", 1)];

        DashboardAdminDto resultado = await _servico.ObterDashboardAdminAsync(
            TestContext.Current.CancellationToken);

        Assert.Equal(Inicio, _dashboard.AgoraRecebido);
        Assert.Equal(Inicio.AddDays(3), _dashboard.LimiteRecebido);
        Assert.Equal(DashboardService.TamanhoLista, _dashboard.MaximoRecebido);
        Assert.Equal(8, resultado.Indicadores.TotalLivros);
        Assert.Equal(1, resultado.Indicadores.EmprestimosAtrasados);
        Assert.Equal("1984", Assert.Single(resultado.Atrasados).LivroTitulo);
        Assert.Equal("O Hobbit", Assert.Single(resultado.ProximosVencimentos).LivroTitulo);
        Assert.Equal("1984", Assert.Single(resultado.LivrosMaisEmprestados).Titulo);
    }

    [Fact]
    public async Task ResumoLeitor_ContaAtivosAtrasadosEProximoVencimento()
    {
        _emprestimos.DoLeitor =
        [
            Emprestimo("Atrasado", Inicio.AddDays(-2)),
            Emprestimo("Vence em dez dias", Inicio.AddDays(10)),
            Emprestimo("Vence em dois dias", Inicio.AddDays(2)),
            Emprestimo("Já devolvido", Inicio.AddDays(-20), ativo: false),
        ];

        ResumoLeitorDto resumo = await _servico.ObterResumoLeitorAsync(
            TestContext.Current.CancellationToken);

        Assert.Equal("leitor-1", _emprestimos.LeitorConsultado);
        Assert.Equal(3, resumo.EmprestimosAtivos);
        Assert.Equal(1, resumo.EmprestimosAtrasados);
        Assert.True(resumo.PossuiAtraso);
        Assert.Equal(1, resumo.LivrosDevolvidos);
        // O atrasado não é o "próximo vencimento": ele tem alerta próprio.
        Assert.Equal("Vence em dois dias", resumo.ProximoVencimento!.LivroTitulo);
    }

    [Fact]
    public async Task ResumoLeitor_SemUsuarioAutenticado_RetornaVazioSemConsultar()
    {
        _usuario.Id = null;

        ResumoLeitorDto resumo = await _servico.ObterResumoLeitorAsync(
            TestContext.Current.CancellationToken);

        Assert.Equal(0, resumo.EmprestimosAtivos);
        Assert.Null(resumo.ProximoVencimento);
        Assert.Null(_emprestimos.LeitorConsultado);
    }

    private sealed class RelogioFalso(DateTime agora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(agora);
    }

    private sealed class UsuarioAtualFalso : IUsuarioAtual
    {
        public bool Autenticado => Id is not null;
        public string? Id { get; set; }
        public string? Nome => "Usuário Teste";
        public IReadOnlyCollection<string> Papeis => [Application.Abstracoes.Papeis.Leitor];
        public bool EhAdmin => false;
    }

    private sealed class RepositorioDashboardFalso : IDashboardRepository
    {
        public IndicadoresDashboard Indicadores { get; set; } = new(0, 0, 0, 0, 0, 0, 0);
        public IReadOnlyList<EmprestimoDto> Atrasados { get; set; } = [];
        public IReadOnlyList<EmprestimoDto> Vencimentos { get; set; } = [];
        public IReadOnlyList<LivroMaisEmprestadoDto> MaisEmprestados { get; set; } = [];
        public DateTime AgoraRecebido { get; private set; }
        public DateTime LimiteRecebido { get; private set; }
        public int MaximoRecebido { get; private set; }

        public Task<IndicadoresDashboard> ObterIndicadoresAsync(
            DateTime agora, DateTime limiteVencimento,
            CancellationToken cancellationToken = default)
        {
            AgoraRecebido = agora;
            LimiteRecebido = limiteVencimento;
            return Task.FromResult(Indicadores);
        }

        public Task<IReadOnlyList<EmprestimoDto>> ListarAtrasadosAsync(
            DateTime agora, int maximo, CancellationToken cancellationToken = default)
        {
            MaximoRecebido = maximo;
            return Task.FromResult(Atrasados);
        }

        public Task<IReadOnlyList<EmprestimoDto>> ListarProximosVencimentosAsync(
            DateTime agora, DateTime limiteVencimento, int maximo,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Vencimentos);

        public Task<IReadOnlyList<EmprestimoDto>> ListarDevolucoesRecentesAsync(
            DateTime agora, int maximo, CancellationToken cancellationToken = default) =>
            Task.FromResult((IReadOnlyList<EmprestimoDto>)[]);

        public Task<IReadOnlyList<LivroMaisEmprestadoDto>> ListarLivrosMaisEmprestadosAsync(
            int maximo, CancellationToken cancellationToken = default) =>
            Task.FromResult(MaisEmprestados);
    }

    private sealed class RepositorioEmprestimosFalso : IEmprestimoRepository
    {
        public IReadOnlyList<EmprestimoDto> DoLeitor { get; set; } = [];
        public string? LeitorConsultado { get; private set; }

        public Task<IReadOnlyList<EmprestimoDto>> ListarDoLeitorAsync(
            string leitorId, DateTime agora, CancellationToken cancellationToken = default)
        {
            LeitorConsultado = leitorId;
            return Task.FromResult(DoLeitor);
        }

        public Task<Domain.Emprestimos.Emprestimo?> ObterPorIdAsync(
            Guid id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Domain.Emprestimos.Emprestimo>> ListarAtivosDoLeitorAsync(
            string leitorId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<int> ContarAtivosDoLeitorAsync(
            string leitorId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> LeitorPossuiAtrasoAsync(
            string leitorId, DateTime agora, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> LivroPossuiEmprestimoAtivoAsync(
            Guid livroId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<HistoricoEmprestimoDto>> ListarHistoricoDoLivroAsync(
            Guid livroId, DateTime agora, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<EmprestimoDto?> ObterDetalhesAsync(
            Guid id, DateTime agora, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<EmprestimoDto>> ListarGerencialAsync(
            SituacaoEmprestimo situacao, DateTime agora,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public void Adicionar(Domain.Emprestimos.Emprestimo emprestimo) =>
            throw new NotSupportedException();
    }
}
