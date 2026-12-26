using Emprestimos.Application.Abstracoes;
using Emprestimos.Application.Comum;
using Emprestimos.Domain.Comum;
using Emprestimos.Domain.Emprestimos;
using Emprestimos.Domain.Livros;

namespace Emprestimos.Application.Emprestimos;

/// <summary>
/// Emprestar, renovar e devolver com as regras aprovadas: prazo de 14 dias,
/// 1 renovação, bloqueio por atraso e limite de 3 ativos por leitor.
/// A baixa/devolução do exemplar e o empréstimo são gravados na mesma
/// transação (UnitOfWork); o token xmin do livro faz o segundo pedido
/// simultâneo pelo último exemplar falhar com mensagem amigável.
/// </summary>
public sealed class EmprestimoService(
    ILivroRepository livros,
    IEmprestimoRepository emprestimos,
    ILeitorRepository leitores,
    IUsuarioAtual usuarioAtual,
    IUnitOfWork unitOfWork,
    TimeProvider relogio) : IEmprestimoService
{
    public const string CodigoNaoEncontrado = "emprestimo_nao_encontrado";
    public const string CodigoLivroNaoEncontrado = "livro_nao_encontrado";
    public const string CodigoLeitorInvalido = "leitor_invalido";
    public const string CodigoLeitorComAtraso = "leitor_com_atraso";
    public const string CodigoLimiteAtivos = "limite_emprestimos_ativos";
    public const string CodigoAcessoNegado = "acesso_negado";

    public async Task<Resultado<Guid>> EmprestarAsync(
        Guid livroId, string? leitorIdDestino = null,
        CancellationToken cancellationToken = default)
    {
        if (!usuarioAtual.Autenticado || usuarioAtual.Id is null)
        {
            return Resultado<Guid>.Falhar(CodigoAcessoNegado, "Entre para registrar um empréstimo.");
        }

        // Leitor só empresta para si; destino diferente exige Admin.
        string leitorId = usuarioAtual.Id;
        if (!string.IsNullOrWhiteSpace(leitorIdDestino)
            && !string.Equals(leitorIdDestino, usuarioAtual.Id, StringComparison.Ordinal))
        {
            if (!usuarioAtual.EhAdmin)
            {
                return Resultado<Guid>.Falhar(
                    CodigoAcessoNegado, "Você só pode registrar empréstimos para si.");
            }

            if (!await leitores.EhLeitorAsync(leitorIdDestino, cancellationToken))
            {
                return Resultado<Guid>.Falhar(
                    CodigoLeitorInvalido, "Selecione um leitor válido para o empréstimo.");
            }

            leitorId = leitorIdDestino;
        }

        Livro? livro = await livros.ObterPorIdAsync(livroId, cancellationToken);
        if (livro is null || livro.Excluido)
        {
            return Resultado<Guid>.Falhar(
                CodigoLivroNaoEncontrado, "Livro não encontrado no catálogo.");
        }

        DateTime agora = Agora();
        if (await emprestimos.LeitorPossuiAtrasoAsync(leitorId, agora, cancellationToken))
        {
            return Resultado<Guid>.Falhar(
                CodigoLeitorComAtraso,
                "Há empréstimo atrasado: devolva o livro em atraso antes de pegar outro.");
        }

        int ativos = await emprestimos.ContarAtivosDoLeitorAsync(leitorId, cancellationToken);
        if (ativos >= RegrasEmprestimo.LimiteAtivosPorLeitor)
        {
            return Resultado<Guid>.Falhar(
                CodigoLimiteAtivos,
                $"Limite de {RegrasEmprestimo.LimiteAtivosPorLeitor} empréstimos ativos por leitor atingido. " +
                "Devolva um livro para pegar outro.");
        }

        try
        {
            // Criar dá baixa no exemplar; empréstimo e baixa vão na mesma
            // transação, protegidos pelo token de concorrência do livro.
            Emprestimo emprestimo = Emprestimo.Criar(livro, leitorId, agora);
            emprestimos.Adicionar(emprestimo);
            await unitOfWork.SalvarAlteracoesAsync(cancellationToken);
            return Resultado<Guid>.Ok(emprestimo.Id);
        }
        catch (DominioException ex)
        {
            return Resultado<Guid>.Falhar(ErroAplicacao.De(ex.Erro));
        }
        catch (ConflitoConcorrenciaException)
        {
            // Outro pedido pegou o último exemplar entre a leitura e a gravação.
            return Resultado<Guid>.Falhar(
                "sem_exemplares_disponiveis",
                "O último exemplar acabou de ser emprestado. Tente outro livro ou aguarde uma devolução.");
        }
    }

    public async Task<Resultado> RenovarAsync(
        Guid emprestimoId, CancellationToken cancellationToken = default)
    {
        Emprestimo? emprestimo = await ObterAcessivelAsync(emprestimoId, cancellationToken);
        if (emprestimo is null)
        {
            return Resultado.Falhar(CodigoNaoEncontrado, MensagemNaoEncontrado);
        }

        try
        {
            emprestimo.Renovar(Agora());
            await unitOfWork.SalvarAlteracoesAsync(cancellationToken);
            return Resultado.Ok();
        }
        catch (DominioException ex)
        {
            return Resultado.Falhar(ErroAplicacao.De(ex.Erro));
        }
        catch (ConflitoConcorrenciaException ex)
        {
            return Resultado.Falhar("conflito_concorrencia", ex.Message);
        }
    }

    public async Task<Resultado> DevolverAsync(
        Guid emprestimoId, CancellationToken cancellationToken = default)
    {
        // Devolução é registrada pela biblioteca (Admin), conforme a especificação.
        if (!usuarioAtual.EhAdmin)
        {
            return Resultado.Falhar(
                CodigoAcessoNegado, "Somente o administrador registra devoluções.");
        }

        Emprestimo? emprestimo =
            await emprestimos.ObterPorIdAsync(emprestimoId, cancellationToken);
        if (emprestimo is null)
        {
            return Resultado.Falhar(CodigoNaoEncontrado, MensagemNaoEncontrado);
        }

        Livro? livro = await livros.ObterPorIdAsync(emprestimo.LivroId, cancellationToken);
        if (livro is null)
        {
            return Resultado.Falhar(CodigoLivroNaoEncontrado, "Livro não encontrado no catálogo.");
        }

        try
        {
            // Segunda devolução cai no erro de domínio "já devolvido":
            // aviso para o usuário, sem mexer na disponibilidade de novo.
            emprestimo.Devolver(livro, Agora());
            await unitOfWork.SalvarAlteracoesAsync(cancellationToken);
            return Resultado.Ok();
        }
        catch (DominioException ex)
        {
            return Resultado.Falhar(ErroAplicacao.De(ex.Erro));
        }
        catch (ConflitoConcorrenciaException ex)
        {
            return Resultado.Falhar("conflito_concorrencia", ex.Message);
        }
    }

    public async Task<Resultado<EmprestimoDto>> ObterDetalhesAsync(
        Guid emprestimoId, CancellationToken cancellationToken = default)
    {
        EmprestimoDto? dto =
            await emprestimos.ObterDetalhesAsync(emprestimoId, Agora(), cancellationToken);
        if (dto is null || !PodeAcessar(dto.LeitorId))
        {
            return Resultado<EmprestimoDto>.Falhar(CodigoNaoEncontrado, MensagemNaoEncontrado);
        }

        return Resultado<EmprestimoDto>.Ok(dto);
    }

    public async Task<MeusEmprestimosDto> ListarMeusAsync(
        CancellationToken cancellationToken = default)
    {
        if (usuarioAtual.Id is null)
        {
            return new MeusEmprestimosDto([], []);
        }

        IReadOnlyList<EmprestimoDto> todos = await emprestimos.ListarDoLeitorAsync(
            usuarioAtual.Id, Agora(), cancellationToken);
        return new MeusEmprestimosDto(
            todos.Where(e => e.Ativo).OrderBy(e => e.DataPrevistaDevolucao).ToList(),
            todos.Where(e => !e.Ativo).OrderByDescending(e => e.DataDevolucao).ToList());
    }

    public Task<IReadOnlyList<EmprestimoDto>> ListarGerencialAsync(
        SituacaoEmprestimo situacao, CancellationToken cancellationToken = default) =>
        emprestimos.ListarGerencialAsync(situacao, Agora(), cancellationToken);

    public Task<IReadOnlyList<LeitorOpcaoDto>> ListarLeitoresAsync(
        CancellationToken cancellationToken = default) =>
        leitores.ListarLeitoresAsync(cancellationToken);

    private const string MensagemNaoEncontrado = "Empréstimo não encontrado.";

    private DateTime Agora() => relogio.GetUtcNow().UtcDateTime;

    private bool PodeAcessar(string leitorId) =>
        usuarioAtual.EhAdmin
        || string.Equals(usuarioAtual.Id, leitorId, StringComparison.Ordinal);

    /// <summary>Empréstimo do dono ou qualquer um para Admin; alheio é "não encontrado".</summary>
    private async Task<Emprestimo?> ObterAcessivelAsync(
        Guid emprestimoId, CancellationToken cancellationToken)
    {
        Emprestimo? emprestimo =
            await emprestimos.ObterPorIdAsync(emprestimoId, cancellationToken);
        return emprestimo is not null && PodeAcessar(emprestimo.LeitorId)
            ? emprestimo
            : null;
    }
}
