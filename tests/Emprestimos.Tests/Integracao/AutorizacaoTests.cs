using System.Net;

namespace Emprestimos.Tests.Integracao;

public sealed class AutorizacaoTests(FabricaAplicacaoWeb fabrica)
    : IClassFixture<FabricaAplicacaoWeb>
{
    [Theory]
    [InlineData("/MinhaArea")]
    [InlineData("/Admin")]
    public async Task Visitante_EmAreaProtegida_RedirecionaParaEntrar(string url)
    {
        HttpClient cliente = fabrica.CriarCliente();

        HttpResponseMessage resposta = await cliente.GetAsync(url, TestContext.Current.CancellationToken);

        AjudanteHttp.GarantirRedirecionamento(resposta, "/Conta/Entrar");
        Assert.Contains("ReturnUrl", resposta.Headers.Location?.ToString() ?? string.Empty);
    }

    [Fact]
    public async Task Leitor_EmAreaAdmin_EhBarrado()
    {
        HttpClient cliente = fabrica.CriarCliente();
        await AjudanteHttp.EntrarAsync(
            cliente, FabricaAplicacaoWeb.LeitorEmail, FabricaAplicacaoWeb.LeitorSenha);

        HttpResponseMessage resposta = await cliente.GetAsync("/Admin", TestContext.Current.CancellationToken);

        AjudanteHttp.GarantirRedirecionamento(resposta, "/Conta/AcessoNegado");
    }

    [Fact]
    public async Task Admin_AcessaPainelAdminEMinhaArea()
    {
        HttpClient cliente = fabrica.CriarCliente();
        HttpResponseMessage login = await AjudanteHttp.EntrarAsync(
            cliente, FabricaAplicacaoWeb.AdminEmail, FabricaAplicacaoWeb.AdminSenha);
        AjudanteHttp.GarantirRedirecionamento(login, "/MinhaArea");

        HttpResponseMessage admin = await cliente.GetAsync("/Admin", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, admin.StatusCode);
        Assert.Contains("Painel do administrador", System.Net.WebUtility.HtmlDecode(await admin.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)));

        HttpResponseMessage minhaArea = await cliente.GetAsync("/MinhaArea", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, minhaArea.StatusCode);
    }

    [Fact]
    public async Task PaginaInicial_Publica_ComCabecalhosDeSeguranca()
    {
        HttpClient cliente = fabrica.CriarCliente();

        HttpResponseMessage resposta = await cliente.GetAsync("/", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("nosniff",
            Assert.Single(resposta.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("DENY",
            Assert.Single(resposta.Headers.GetValues("X-Frame-Options")));
        Assert.True(resposta.Headers.Contains("Content-Security-Policy"));

        string html = System.Net.WebUtility.HtmlDecode(await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Contains("Empréstimos de Livros", html);
        Assert.Contains("Entrar", html);
        Assert.Contains("Cadastrar", html);
    }
}
