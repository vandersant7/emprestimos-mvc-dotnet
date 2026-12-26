using Emprestimos.Application.Abstracoes;
using Emprestimos.Application.Comum;
using Emprestimos.Domain.Comum;
using Emprestimos.Domain.Livros;

namespace Emprestimos.Application.Livros;

public sealed class LivroService(
    ILivroRepository livros,
    IEmprestimoRepository emprestimos,
    IUnitOfWork unitOfWork,
    TimeProvider relogio) : ILivroService
{
    public const string CodigoNaoEncontrado = "livro_nao_encontrado";
    public const string CodigoIsbnDuplicado = "isbn_duplicado";

    private const int TamanhoPaginaMinimo = 1;
    private const int TamanhoPaginaMaximo = 50;

    public async Task<CatalogoDto> ListarCatalogoAsync(
        FiltroCatalogo filtro, CancellationToken cancellationToken = default)
    {
        int pagina = Math.Max(1, filtro.Pagina);
        int tamanho = Math.Clamp(filtro.TamanhoPagina, TamanhoPaginaMinimo, TamanhoPaginaMaximo);
        FiltroCatalogo filtroEfetivo = filtro with { Pagina = pagina, TamanhoPagina = tamanho };

        (IReadOnlyList<Livro> itens, int total) =
            await livros.ListarCatalogoAsync(filtroEfetivo, cancellationToken);
        IReadOnlyList<string> categorias = await livros.ListarCategoriasAsync(cancellationToken);

        var resumos = itens.Select(ParaResumo).ToList();
        return new CatalogoDto(
            new PaginaResultado<LivroResumoDto>(resumos, total, pagina, tamanho),
            categorias);
    }

    public async Task<Resultado<LivroDetalhesDto>> ObterDetalhesAsync(
        Guid id, bool incluirHistorico, CancellationToken cancellationToken = default)
    {
        Livro? livro = await livros.ObterPorIdAsync(id, cancellationToken);
        if (livro is null || livro.Excluido)
        {
            return Resultado<LivroDetalhesDto>.Falhar(
                CodigoNaoEncontrado, "Livro não encontrado no catálogo.");
        }

        IReadOnlyList<HistoricoEmprestimoDto>? historico = incluirHistorico
            ? await emprestimos.ListarHistoricoDoLivroAsync(id, Agora(), cancellationToken)
            : null;

        return Resultado<LivroDetalhesDto>.Ok(new LivroDetalhesDto(
            livro.Id, livro.Titulo, livro.Autor, livro.Isbn.Valor, livro.AnoPublicacao,
            livro.Categoria, livro.QuantidadeTotal, livro.QuantidadeDisponivel,
            livro.CriadoEm, livro.AtualizadoEm, historico));
    }

    public async Task<Resultado<Guid>> CriarAsync(
        DadosLivro dados, CancellationToken cancellationToken = default)
    {
        try
        {
            Livro livro = Livro.Criar(
                dados.Titulo, dados.Autor, dados.Isbn, dados.AnoPublicacao,
                dados.Categoria, dados.QuantidadeTotal, Agora());

            if (await livros.ExisteIsbnAsync(livro.Isbn, null, cancellationToken))
            {
                return Resultado<Guid>.Falhar(CodigoIsbnDuplicado, MensagemIsbnDuplicado);
            }

            livros.Adicionar(livro);
            await unitOfWork.SalvarAlteracoesAsync(cancellationToken);
            return Resultado<Guid>.Ok(livro.Id);
        }
        catch (DominioException ex)
        {
            return Resultado<Guid>.Falhar(ErroAplicacao.De(ex.Erro));
        }
        catch (ViolacaoUnicidadeException)
        {
            // Corrida entre a checagem e o índice único do banco.
            return Resultado<Guid>.Falhar(CodigoIsbnDuplicado, MensagemIsbnDuplicado);
        }
    }

    public async Task<Resultado> EditarAsync(
        Guid id, DadosLivro dados, CancellationToken cancellationToken = default)
    {
        Livro? livro = await livros.ObterPorIdAsync(id, cancellationToken);
        if (livro is null || livro.Excluido)
        {
            return Resultado.Falhar(CodigoNaoEncontrado, "Livro não encontrado no catálogo.");
        }

        try
        {
            if (!Isbn.TentarCriar(dados.Isbn, out Isbn isbn))
            {
                throw ErrosDominio.IsbnInvalido();
            }

            if (await livros.ExisteIsbnAsync(isbn, id, cancellationToken))
            {
                return Resultado.Falhar(CodigoIsbnDuplicado, MensagemIsbnDuplicado);
            }

            DateTime agora = Agora();
            livro.AtualizarDados(
                dados.Titulo, dados.Autor, dados.Isbn, dados.AnoPublicacao,
                dados.Categoria, agora);
            livro.AlterarQuantidadeTotal(dados.QuantidadeTotal, agora);
            await unitOfWork.SalvarAlteracoesAsync(cancellationToken);
            return Resultado.Ok();
        }
        catch (DominioException ex)
        {
            return Resultado.Falhar(ErroAplicacao.De(ex.Erro));
        }
        catch (ViolacaoUnicidadeException)
        {
            return Resultado.Falhar(CodigoIsbnDuplicado, MensagemIsbnDuplicado);
        }
        catch (ConflitoConcorrenciaException ex)
        {
            return Resultado.Falhar("conflito_concorrencia", ex.Message);
        }
    }

    public async Task<Resultado> ExcluirAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        Livro? livro = await livros.ObterPorIdAsync(id, cancellationToken);
        if (livro is null || livro.Excluido)
        {
            return Resultado.Falhar(CodigoNaoEncontrado, "Livro não encontrado no catálogo.");
        }

        try
        {
            bool possuiAtivo = await emprestimos.LivroPossuiEmprestimoAtivoAsync(
                id, cancellationToken);
            livro.Excluir(possuiAtivo, Agora());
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

    private const string MensagemIsbnDuplicado =
        "Já existe um livro no catálogo com este ISBN.";

    private DateTime Agora() => relogio.GetUtcNow().UtcDateTime;

    private static LivroResumoDto ParaResumo(Livro livro) => new(
        livro.Id, livro.Titulo, livro.Autor, livro.Isbn.Valor, livro.AnoPublicacao,
        livro.Categoria, livro.QuantidadeTotal, livro.QuantidadeDisponivel);
}
