using EmprestimosApp.Models;
using EmprestimosApp.Models.DTOs;
using EmprestimosApp.Services.LoginService;
using Microsoft.AspNetCore.Mvc;

namespace EmprestimosApp.Controllers
{
    public class LoginController : Controller
    {
        private readonly ILoginService _login;
        public LoginController(ILoginService login)
        {
            _login = login;
        }
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Registrar()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Registrar(UsuarioRegistroDTO dto)
        {
            if (ModelState.IsValid)
            {
                var usuario = await _login.RegistrarUsuario(dto);

                if (usuario.Status)
                {
                    TempData["MensagemSucesso"] = usuario.Mensagem;
                } else
                {
                    TempData["MensagemErro"] = usuario.Mensagem;
                    return View(dto);
                }

                return RedirectToAction("Index");
            }
            else
            {

                return View(dto);
            }

        }
    }
}
