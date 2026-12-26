using Emprestimos.Application.Abstracoes;
using Emprestimos.Infrastructure.Identidade;
using Emprestimos.Web.Models.Conta;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Emprestimos.Web.Controllers;

public sealed class ContaController(
    UserManager<UsuarioAplicacao> usuarios,
    SignInManager<UsuarioAplicacao> login,
    ILogger<ContaController> logger) : Controller
{
    // Mensagem única para e-mail inexistente, senha errada e conta
    // bloqueada: a resposta não revela se a conta existe.
    private const string MensagemLoginInvalido =
        "E-mail ou senha inválidos, ou conta temporariamente bloqueada. Tente novamente.";

    [HttpGet]
    public IActionResult Registrar()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "MinhaArea");
        }

        return View(new RegistrarViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Registrar(RegistrarViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        var usuario = new UsuarioAplicacao
        {
            UserName = modelo.Email.Trim(),
            Email = modelo.Email.Trim(),
            Nome = modelo.Nome.Trim(),
            Sobrenome = modelo.Sobrenome.Trim(),
        };

        IdentityResult resultado = await usuarios.CreateAsync(usuario, modelo.Senha);
        if (!resultado.Succeeded)
        {
            foreach (IdentityError erro in resultado.Errors)
            {
                // Duplicidade vira mensagem genérica, sem confirmar a conta.
                string mensagem = erro.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                    or nameof(IdentityErrorDescriber.DuplicateUserName)
                    ? "Não foi possível concluir o cadastro com os dados informados."
                    : erro.Description;
                ModelState.AddModelError(string.Empty, mensagem);
            }

            return View(modelo);
        }

        // Quem se registra entra como Leitor; Admin só via seed/gestão.
        await usuarios.AddToRoleAsync(usuario, Papeis.Leitor);
        await login.SignInAsync(usuario, isPersistent: false);
        logger.LogInformation("Nova conta de leitor registrada.");
        TempData["Sucesso"] = "Conta criada. Bem-vindo(a)!";
        return RedirectToAction("Index", "MinhaArea");
    }

    [HttpGet]
    public IActionResult Entrar(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "MinhaArea");
        }

        return View(new EntrarViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    public async Task<IActionResult> Entrar(EntrarViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        Microsoft.AspNetCore.Identity.SignInResult resultado =
            await login.PasswordSignInAsync(
                modelo.Email.Trim(), modelo.Senha, modelo.LembrarDeMim,
                lockoutOnFailure: true);

        if (!resultado.Succeeded)
        {
            ModelState.AddModelError(string.Empty, MensagemLoginInvalido);
            return View(modelo);
        }

        // Só redireciona para endereços locais (evita open redirect).
        if (!string.IsNullOrWhiteSpace(modelo.ReturnUrl) && Url.IsLocalUrl(modelo.ReturnUrl))
        {
            return LocalRedirect(modelo.ReturnUrl);
        }

        return RedirectToAction("Index", "MinhaArea");
    }

    [HttpPost]
    public async Task<IActionResult> Sair()
    {
        await login.SignOutAsync();
        TempData["Sucesso"] = "Você saiu da sua conta.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AcessoNegado() => View();
}
