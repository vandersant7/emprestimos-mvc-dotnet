using System.Net;
using Emprestimos.Application.Abstracoes;
using Emprestimos.Infrastructure.Identidade;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Emprestimos.Tests.Integracao;

public sealed class ContaTests(FabricaAplicacaoWeb fabrica)
    : IClassFixture<FabricaAplicacaoWeb>
{
    private const string SenhaValida = "SenhaTeste1";

    private static string EmailUnico() => $"leitora-{Guid.NewGuid():N}@teste.local";

    [Fact]
    public async Task Registro_CriaContaComoLeitor_EEntraNaMinhaArea()
    {
        HttpClient cliente = fabrica.CriarCliente();
        string email = EmailUnico();

        HttpResponseMessage resposta = await AjudanteHttp.RegistrarAsync(cliente, email, SenhaValida);

        AjudanteHttp.GarantirRedirecionamento(resposta, "/MinhaArea");

        HttpResponseMessage minhaArea = await cliente.GetAsync("/MinhaArea", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, minhaArea.StatusCode);
        string html = System.Net.WebUtility.HtmlDecode(await minhaArea.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Contains("Maria Leitora", html);
        Assert.Contains(Papeis.Leitor, html);

        using IServiceScope escopo = fabrica.Services.CreateScope();
        UserManager<UsuarioAplicacao> usuarios =
            escopo.ServiceProvider.GetRequiredService<UserManager<UsuarioAplicacao>>();
        UsuarioAplicacao? usuario = await usuarios.FindByEmailAsync(email);
        Assert.NotNull(usuario);
        Assert.True(await usuarios.IsInRoleAsync(usuario, Papeis.Leitor));
        Assert.False(await usuarios.IsInRoleAsync(usuario, Papeis.Admin));
    }

    [Fact]
    public async Task Registro_ComEmailRepetido_NaoConfirmaExistenciaDaConta()
    {
        HttpClient cliente = fabrica.CriarCliente();
        string email = EmailUnico();
        await AjudanteHttp.RegistrarAsync(cliente, email, SenhaValida);

        HttpClient outroCliente = fabrica.CriarCliente();
        HttpResponseMessage resposta =
            await AjudanteHttp.RegistrarAsync(outroCliente, email, SenhaValida);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        string html = System.Net.WebUtility.HtmlDecode(await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Contains("Não foi possível concluir o cadastro", html);
        Assert.DoesNotContain("Já existe uma conta", html);
    }

    [Fact]
    public async Task Login_ComSenhaErradaOuEmailInexistente_MensagemGenerica()
    {
        HttpClient cliente = fabrica.CriarCliente();

        HttpResponseMessage senhaErrada = await AjudanteHttp.EntrarAsync(
            cliente, FabricaAplicacaoWeb.LeitorEmail, "SenhaErrada1");
        HttpResponseMessage emailInexistente = await AjudanteHttp.EntrarAsync(
            cliente, EmailUnico(), SenhaValida);

        foreach (HttpResponseMessage resposta in new[] { senhaErrada, emailInexistente })
        {
            Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
            string html = System.Net.WebUtility.HtmlDecode(await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Contains("E-mail ou senha inválidos", html);
        }
    }

    [Fact]
    public async Task Login_AposCincoFalhas_BloqueiaMesmoComSenhaCorreta()
    {
        HttpClient cliente = fabrica.CriarCliente();
        string email = EmailUnico();
        await AjudanteHttp.RegistrarAsync(cliente, email, SenhaValida);

        // Sai para tentar entrar com a senha errada.
        HttpResponseMessage sair = await AjudanteHttp.PostarFormularioAsync(
            cliente, "/MinhaArea", "/Conta/Sair");
        AjudanteHttp.GarantirRedirecionamento(sair, "/");

        for (int tentativa = 0; tentativa < 5; tentativa++)
        {
            await AjudanteHttp.EntrarAsync(cliente, email, "SenhaErrada1");
        }

        HttpResponseMessage bloqueado = await AjudanteHttp.EntrarAsync(cliente, email, SenhaValida);
        Assert.Equal(HttpStatusCode.OK, bloqueado.StatusCode);
        string html = System.Net.WebUtility.HtmlDecode(await bloqueado.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Contains("E-mail ou senha inválidos", html);

        using IServiceScope escopo = fabrica.Services.CreateScope();
        UserManager<UsuarioAplicacao> usuarios =
            escopo.ServiceProvider.GetRequiredService<UserManager<UsuarioAplicacao>>();
        UsuarioAplicacao? usuario = await usuarios.FindByEmailAsync(email);
        Assert.NotNull(usuario);
        Assert.True(await usuarios.IsLockedOutAsync(usuario));
    }

    [Fact]
    public async Task Login_ComReturnUrlExterno_NaoRedirecionaParaFora()
    {
        HttpClient cliente = fabrica.CriarCliente();

        HttpResponseMessage resposta = await AjudanteHttp.EntrarAsync(
            cliente, FabricaAplicacaoWeb.LeitorEmail, FabricaAplicacaoWeb.LeitorSenha,
            returnUrl: "https://exemplo-malicioso.invalid/roubo");

        AjudanteHttp.GarantirRedirecionamento(resposta, "/MinhaArea");
        Assert.DoesNotContain(
            "exemplo-malicioso", resposta.Headers.Location?.ToString() ?? string.Empty);
    }

    [Fact]
    public async Task Login_CookieHttpOnlyESameSiteLax()
    {
        HttpClient cliente = fabrica.CriarCliente();

        HttpResponseMessage resposta = await AjudanteHttp.EntrarAsync(
            cliente, FabricaAplicacaoWeb.LeitorEmail, FabricaAplicacaoWeb.LeitorSenha);

        AjudanteHttp.GarantirRedirecionamento(resposta, "/MinhaArea");
        string cookies = string.Join(
            ";", resposta.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.Contains("emprestimos.auth", cookies);
        Assert.Contains("httponly", cookies);
        Assert.Contains("samesite=lax", cookies);
    }
}
