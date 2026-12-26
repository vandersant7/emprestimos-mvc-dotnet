using Emprestimos.Application.Abstracoes;
using Emprestimos.Application.Comum;
using Emprestimos.Application.Livros;
using Emprestimos.Web.Models.Livros;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Emprestimos.Web.Controllers;

/// <summary>
/// Catálogo de livros: consulta para Leitor/Admin, gestão somente Admin.
/// A autorização é aplicada no servidor, não só escondendo botões.
/// </summary>
[Authorize(Policy = PoliticasAutorizacao.LeitorOuAdmin)]
[Route("Livros")]
public sealed class LivrosController(
    ILivroService livros, IUsuarioAtual usuarioAtual) : Controller
{
    private const int TamanhoPagina = 12;

    [HttpGet("")]
    public async Task<IActionResult> Index(
        string? termo,
        string? categoria,
        FiltroDisponibilidade disponibilidade = FiltroDisponibilidade.Todos,
        OrdenacaoCatalogo ordenacao = OrdenacaoCatalogo.Titulo,
        int pagina = 1,
        CancellationToken cancellationToken = default)
    {
        CatalogoDto catalogo = await livros.ListarCatalogoAsync(
            new FiltroCatalogo(termo, categoria, disponibilidade, ordenacao, pagina, TamanhoPagina),
            cancellationToken);

        return View(new CatalogoViewModel
        {
            Catalogo = catalogo,
            Termo = termo,
            Categoria = categoria,
            Disponibilidade = disponibilidade,
            Ordenacao = ordenacao,
            EhAdmin = usuarioAtual.EhAdmin,
        });
    }

    [HttpGet("Detalhes/{id:guid}")]
    public async Task<IActionResult> Detalhes(Guid id, CancellationToken cancellationToken)
    {
        Resultado<LivroDetalhesDto> resultado = await livros.ObterDetalhesAsync(
            id, incluirHistorico: usuarioAtual.EhAdmin, cancellationToken);
        return resultado.Sucesso ? View(resultado.Valor) : NotFound();
    }

    [Authorize(Policy = PoliticasAutorizacao.SomenteAdmin)]
    [HttpGet("Criar")]
    public IActionResult Criar() => View(new LivroFormularioViewModel());

    [Authorize(Policy = PoliticasAutorizacao.SomenteAdmin)]
    [HttpPost("Criar")]
    public async Task<IActionResult> Criar(
        LivroFormularioViewModel modelo, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        Resultado<Guid> resultado = await livros.CriarAsync(modelo.ParaDados(), cancellationToken);
        if (resultado.Falha)
        {
            AdicionarErro(resultado.Erro!);
            return View(modelo);
        }

        TempData["Sucesso"] = "Livro cadastrado no catálogo.";
        return RedirectToAction(nameof(Detalhes), new { id = resultado.Valor });
    }

    [Authorize(Policy = PoliticasAutorizacao.SomenteAdmin)]
    [HttpGet("Editar/{id:guid}")]
    public async Task<IActionResult> Editar(Guid id, CancellationToken cancellationToken)
    {
        Resultado<LivroDetalhesDto> resultado = await livros.ObterDetalhesAsync(
            id, incluirHistorico: false, cancellationToken);
        return resultado.Sucesso
            ? View(LivroFormularioViewModel.De(resultado.Valor!))
            : NotFound();
    }

    [Authorize(Policy = PoliticasAutorizacao.SomenteAdmin)]
    [HttpPost("Editar/{id:guid}")]
    public async Task<IActionResult> Editar(
        Guid id, LivroFormularioViewModel modelo, CancellationToken cancellationToken)
    {
        modelo.Id = id;
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        Resultado resultado = await livros.EditarAsync(id, modelo.ParaDados(), cancellationToken);
        if (resultado.Falha)
        {
            if (resultado.Erro!.Codigo == LivroService.CodigoNaoEncontrado)
            {
                return NotFound();
            }

            AdicionarErro(resultado.Erro);
            return View(modelo);
        }

        TempData["Sucesso"] = "Livro atualizado.";
        return RedirectToAction(nameof(Detalhes), new { id });
    }

    [Authorize(Policy = PoliticasAutorizacao.SomenteAdmin)]
    [HttpGet("Excluir/{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancellationToken)
    {
        Resultado<LivroDetalhesDto> resultado = await livros.ObterDetalhesAsync(
            id, incluirHistorico: false, cancellationToken);
        return resultado.Sucesso ? View(resultado.Valor) : NotFound();
    }

    [Authorize(Policy = PoliticasAutorizacao.SomenteAdmin)]
    [HttpPost("Excluir/{id:guid}")]
    public async Task<IActionResult> ExcluirConfirmado(
        Guid id, CancellationToken cancellationToken)
    {
        Resultado resultado = await livros.ExcluirAsync(id, cancellationToken);
        if (resultado.Falha)
        {
            if (resultado.Erro!.Codigo == LivroService.CodigoNaoEncontrado)
            {
                return NotFound();
            }

            TempData["Erro"] = resultado.Erro.Mensagem;
            return RedirectToAction(nameof(Detalhes), new { id });
        }

        TempData["Sucesso"] = "Livro excluído do catálogo.";
        return RedirectToAction(nameof(Index));
    }

    private void AdicionarErro(ErroAplicacao erro)
    {
        // Erros de campo voltam para o campo; os demais, para o resumo.
        string campo = erro.Codigo switch
        {
            "isbn_invalido" or LivroService.CodigoIsbnDuplicado =>
                nameof(LivroFormularioViewModel.Isbn),
            "ano_publicacao_invalido" => nameof(LivroFormularioViewModel.AnoPublicacao),
            "quantidade_invalida" or "quantidade_abaixo_dos_emprestados" =>
                nameof(LivroFormularioViewModel.QuantidadeTotal),
            _ => string.Empty,
        };
        ModelState.AddModelError(campo, erro.Mensagem);
    }
}
