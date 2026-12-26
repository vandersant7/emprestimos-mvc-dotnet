using Emprestimos.Application.Abstracoes;
using Emprestimos.Application.Comum;
using Emprestimos.Application.Emprestimos;
using Emprestimos.Application.Livros;
using Emprestimos.Web.Models.Emprestimos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Emprestimos.Web.Controllers;

/// <summary>
/// Empréstimos: Leitor empresta para si e renova os próprios; Admin
/// empresta para qualquer leitor, devolve e vê a lista gerencial.
/// As regras e a posse são aplicadas no serviço, não só nas telas.
/// </summary>
[Authorize(Policy = PoliticasAutorizacao.LeitorOuAdmin)]
[Route("Emprestimos")]
public sealed class EmprestimosController(
    IEmprestimoService emprestimos,
    ILivroService livros,
    IUsuarioAtual usuarioAtual) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        MeusEmprestimosDto meus = await emprestimos.ListarMeusAsync(cancellationToken);
        return View(new MeusEmprestimosViewModel { Emprestimos = meus });
    }

    [Authorize(Policy = PoliticasAutorizacao.SomenteAdmin)]
    [HttpGet("Gerencial")]
    public async Task<IActionResult> Gerencial(
        SituacaoEmprestimo situacao = SituacaoEmprestimo.Todos,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<EmprestimoDto> lista =
            await emprestimos.ListarGerencialAsync(situacao, cancellationToken);
        return View(new GerencialEmprestimosViewModel
        {
            Emprestimos = lista,
            Situacao = situacao,
        });
    }

    [HttpGet("Emprestar/{livroId:guid}")]
    public async Task<IActionResult> Emprestar(
        Guid livroId, CancellationToken cancellationToken)
    {
        Resultado<LivroDetalhesDto> livro = await livros.ObterDetalhesAsync(
            livroId, incluirHistorico: false, cancellationToken);
        if (livro.Falha)
        {
            return NotFound();
        }

        return View(await MontarEmprestarAsync(livro.Valor!, cancellationToken));
    }

    [HttpPost("Emprestar/{livroId:guid}")]
    public async Task<IActionResult> EmprestarConfirmado(
        Guid livroId, EmprestarViewModel modelo, CancellationToken cancellationToken)
    {
        Resultado<Guid> resultado = await emprestimos.EmprestarAsync(
            livroId,
            usuarioAtual.EhAdmin ? modelo.LeitorId : null,
            cancellationToken);
        if (resultado.Sucesso)
        {
            TempData["Sucesso"] =
                "Empréstimo registrado. Prazo de devolução: 14 dias.";
            return RedirectToAction(usuarioAtual.EhAdmin && !string.IsNullOrWhiteSpace(modelo.LeitorId)
                ? nameof(Gerencial)
                : nameof(Index));
        }

        Resultado<LivroDetalhesDto> livro = await livros.ObterDetalhesAsync(
            livroId, incluirHistorico: false, cancellationToken);
        if (livro.Falha)
        {
            return NotFound();
        }

        ModelState.AddModelError(string.Empty, resultado.Erro!.Mensagem);
        EmprestarViewModel visao = await MontarEmprestarAsync(livro.Valor!, cancellationToken);
        visao.LeitorId = modelo.LeitorId;
        return View(nameof(Emprestar), visao);
    }

    [HttpGet("Renovar/{id:guid}")]
    public async Task<IActionResult> Renovar(Guid id, CancellationToken cancellationToken)
    {
        Resultado<EmprestimoDto> resultado =
            await emprestimos.ObterDetalhesAsync(id, cancellationToken);
        return resultado.Sucesso
            ? View(new ConfirmacaoEmprestimoViewModel { Emprestimo = resultado.Valor! })
            : NotFound();
    }

    [HttpPost("Renovar/{id:guid}")]
    public async Task<IActionResult> RenovarConfirmado(
        Guid id, CancellationToken cancellationToken)
    {
        Resultado resultado = await emprestimos.RenovarAsync(id, cancellationToken);
        if (resultado.Sucesso)
        {
            TempData["Sucesso"] = "Empréstimo renovado por mais 14 dias.";
        }
        else if (resultado.Erro!.Codigo == EmprestimoService.CodigoNaoEncontrado)
        {
            return NotFound();
        }
        else
        {
            TempData["Erro"] = resultado.Erro.Mensagem;
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = PoliticasAutorizacao.SomenteAdmin)]
    [HttpGet("Devolver/{id:guid}")]
    public async Task<IActionResult> Devolver(Guid id, CancellationToken cancellationToken)
    {
        Resultado<EmprestimoDto> resultado =
            await emprestimos.ObterDetalhesAsync(id, cancellationToken);
        return resultado.Sucesso
            ? View(new ConfirmacaoEmprestimoViewModel { Emprestimo = resultado.Valor! })
            : NotFound();
    }

    [Authorize(Policy = PoliticasAutorizacao.SomenteAdmin)]
    [HttpPost("Devolver/{id:guid}")]
    public async Task<IActionResult> DevolverConfirmado(
        Guid id, CancellationToken cancellationToken)
    {
        Resultado resultado = await emprestimos.DevolverAsync(id, cancellationToken);
        if (resultado.Sucesso)
        {
            TempData["Sucesso"] = "Devolução registrada. Exemplar disponível novamente.";
        }
        else if (resultado.Erro!.Codigo == EmprestimoService.CodigoNaoEncontrado)
        {
            return NotFound();
        }
        else
        {
            // Inclui a segunda devolução: aviso, sem efeito duplicado.
            TempData["Erro"] = resultado.Erro.Mensagem;
        }

        return RedirectToAction(nameof(Gerencial));
    }

    private async Task<EmprestarViewModel> MontarEmprestarAsync(
        LivroDetalhesDto livro, CancellationToken cancellationToken) => new()
        {
            Livro = livro,
            EhAdmin = usuarioAtual.EhAdmin,
            Leitores = usuarioAtual.EhAdmin
                ? await emprestimos.ListarLeitoresAsync(cancellationToken)
                : [],
        };
}
