using System.Diagnostics;
using Emprestimos.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace Emprestimos.Web.Controllers;

public sealed class HomeController : Controller
{
    public IActionResult Index() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Erro() =>
        View(new ErroViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
