using Emprestimos.Application.Abstracoes;
using Emprestimos.Application.Dashboard;
using Emprestimos.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Emprestimos.Web.Controllers;

/// <summary>Dashboard gerencial do administrador, com números reais do banco.</summary>
[Authorize(Policy = PoliticasAutorizacao.SomenteAdmin)]
[Route("Admin")]
public sealed class AdminController(
    IUsuarioAtual usuarioAtual, IDashboardService dashboard) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        DashboardAdminDto dados = await dashboard.ObterDashboardAdminAsync(cancellationToken);
        return View(new AdminDashboardViewModel
        {
            Nome = usuarioAtual.Nome ?? string.Empty,
            Dashboard = dados,
        });
    }
}
