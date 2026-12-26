using Emprestimos.Application.Abstracoes;
using Emprestimos.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Emprestimos.Web.Controllers;

/// <summary>
/// Área do leitor. Nesta etapa é provisória; empréstimos e histórico
/// entram nas Etapas 3–5.
/// </summary>
[Authorize(Policy = PoliticasAutorizacao.LeitorOuAdmin)]
[Route("MinhaArea")]
public sealed class MinhaAreaController(IUsuarioAtual usuarioAtual) : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View(new AreaUsuarioViewModel
    {
        Nome = usuarioAtual.Nome ?? string.Empty,
        Papeis = usuarioAtual.Papeis,
    });
}
