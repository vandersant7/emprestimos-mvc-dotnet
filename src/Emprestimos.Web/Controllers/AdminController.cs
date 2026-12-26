using Emprestimos.Application.Abstracoes;
using Emprestimos.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Emprestimos.Web.Controllers;

/// <summary>
/// Área do administrador. Nesta etapa é um painel provisório que prova a
/// autorização; o dashboard gerencial entra na Etapa 5.
/// </summary>
[Authorize(Policy = PoliticasAutorizacao.SomenteAdmin)]
[Route("Admin")]
public sealed class AdminController(IUsuarioAtual usuarioAtual) : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View(new AreaUsuarioViewModel
    {
        Nome = usuarioAtual.Nome ?? string.Empty,
        Papeis = usuarioAtual.Papeis,
    });
}
