using System.Diagnostics;
using Emprestimos.Application.Abstracoes;
using Emprestimos.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace Emprestimos.Web.Controllers;

public sealed class HomeController(IUsuarioAtual usuarioAtual) : Controller
{
    public IActionResult Index() => View(new HomeViewModel
    {
        Autenticado = usuarioAtual.Autenticado,
        Nome = usuarioAtual.Nome,
        EhAdmin = usuarioAtual.EhAdmin,
    });

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Erro() =>
        View(new ErroViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
