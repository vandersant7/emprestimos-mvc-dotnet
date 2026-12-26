using Emprestimos.Application.Abstracoes;
using Emprestimos.Application.Dashboard;
using Emprestimos.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Emprestimos.Web.Controllers;

/// <summary>Área do leitor: resumo dos próprios empréstimos e atalhos.</summary>
[Authorize(Policy = PoliticasAutorizacao.LeitorOuAdmin)]
[Route("MinhaArea")]
public sealed class MinhaAreaController(
    IUsuarioAtual usuarioAtual, IDashboardService dashboard) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ResumoLeitorDto resumo = await dashboard.ObterResumoLeitorAsync(cancellationToken);
        return View(new MinhaAreaViewModel
        {
            Nome = usuarioAtual.Nome ?? string.Empty,
            Papeis = usuarioAtual.Papeis,
            EhAdmin = usuarioAtual.EhAdmin,
            Resumo = resumo,
        });
    }
}
