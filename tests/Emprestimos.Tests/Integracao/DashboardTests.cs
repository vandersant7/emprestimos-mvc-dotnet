using System.Net;

namespace Emprestimos.Tests.Integracao;

/// <summary>
/// Dashboard do Admin com os números do seed de desenvolvimento, área do
/// leitor isolada e home pública. O seed cria 8 livros (19 exemplares) e
/// 3 empréstimos do leitor demo: 1 atrasado (1984), 1 vencendo em 2 dias
/// (O Hobbit) e 1 dentro do prazo (Dom Casmurro).
/// </summary>
public sealed class DashboardTests(FabricaAplicacaoWeb fabrica)
    : IClassFixture<FabricaAplicacaoWeb>
{
    private static async Task<string> HtmlAsync(HttpClient cliente, string url)
    {
        HttpResponseMessage resposta = await cliente.GetAsync(
            url, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return WebUtility.HtmlDecode(
            await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    private async Task<HttpClient> EntrarAsync(string email, string senha)
    {
        HttpClient cliente = fabrica.CriarCliente();
        await AjudanteHttp.EntrarAsync(cliente, email, senha);
        return cliente;
    }

    [Fact]
    public async Task Admin_VeIndicadoresEListasDoSeed()
    {
        HttpClient cliente = await EntrarAsync(
            FabricaAplicacaoWeb.AdminEmail, FabricaAplicacaoWeb.AdminSenha);

        string html = await HtmlAsync(cliente, "/Admin");

        Assert.Contains("Painel do administrador", html);
        Assert.Contains(">8<", html); // livros no catálogo
        Assert.Contains("Livros no catálogo", html);
        Assert.Contains("de 19", html); // exemplares no total
        Assert.Contains("Exemplares disponíveis", html);
        Assert.Contains("Empréstimos ativos", html);
        Assert.Contains("Vencendo em até 3 dias", html);
        Assert.Contains("Leitores cadastrados", html);
        // Listas acionáveis com os empréstimos do seed.
        Assert.Contains("1984", html);
        Assert.Contains("Atrasado há", html);
        Assert.Contains("O Hobbit", html);
        Assert.Contains("Faltam 2 dia(s)", html);
        Assert.Contains("Livros mais emprestados", html);
        Assert.Contains("situacao=Atrasados", html);
    }

    [Fact]
    public async Task Leitor_EhBarradoNoDashboard()
    {
        HttpClient cliente = await EntrarAsync(
            FabricaAplicacaoWeb.LeitorEmail, FabricaAplicacaoWeb.LeitorSenha);

        HttpResponseMessage resposta = await cliente.GetAsync(
            "/Admin", TestContext.Current.CancellationToken);

        AjudanteHttp.GarantirRedirecionamento(resposta, "/Conta/AcessoNegado");
    }

    [Fact]
    public async Task LeitorDemo_VeResumoDosPropriosEmprestimos()
    {
        HttpClient cliente = await EntrarAsync(
            FabricaAplicacaoWeb.LeitorEmail, FabricaAplicacaoWeb.LeitorSenha);

        string html = await HtmlAsync(cliente, "/MinhaArea");

        Assert.Contains("Minha área", html);
        Assert.Contains("empréstimo(s) atrasado(s)", html);
        Assert.Contains("Próximo vencimento", html);
        Assert.Contains("O Hobbit", html);
        Assert.Contains("Faltam 2 dia(s)", html);
        Assert.Contains("Renovar por mais 14 dias", html);
        // Nada do dashboard gerencial vaza para o leitor.
        Assert.DoesNotContain("Leitores cadastrados", html);
        Assert.DoesNotContain("Livros mais emprestados", html);
    }

    [Fact]
    public async Task LeitorNovo_VeResumoVazioSemDadoDeOutros()
    {
        HttpClient cliente = fabrica.CriarCliente();
        string email = $"dashboard-{Guid.NewGuid():N}@teste.local";
        HttpResponseMessage registro = await AjudanteHttp.RegistrarAsync(
            cliente, email, "LeitorTeste1");
        Assert.Equal(HttpStatusCode.Redirect, registro.StatusCode);

        string html = await HtmlAsync(cliente, "/MinhaArea");

        Assert.Contains("Nenhum empréstimo ativo", html);
        Assert.DoesNotContain("O Hobbit", html);
        Assert.DoesNotContain("1984", html);
        Assert.DoesNotContain("Leitor Demo", html);
    }

    [Fact]
    public async Task Visitante_VeHomeComRegrasEChamadaParaCadastro()
    {
        HttpClient cliente = fabrica.CriarCliente();

        string html = await HtmlAsync(cliente, "/");

        Assert.Contains("Como funciona", html);
        Assert.Contains("Regras de empréstimo", html);
        Assert.Contains("14 dias", html);
        Assert.Contains("Criar conta", html);
        Assert.Contains("Entrar", html);
        Assert.DoesNotContain("Meus empréstimos", html);
        Assert.DoesNotContain("Painel do administrador", html);
    }

    [Fact]
    public async Task Admin_VeAtalhosNaHome()
    {
        HttpClient cliente = await EntrarAsync(
            FabricaAplicacaoWeb.AdminEmail, FabricaAplicacaoWeb.AdminSenha);

        string html = await HtmlAsync(cliente, "/");

        Assert.Contains("Ver catálogo", html);
        Assert.Contains("Meus empréstimos", html);
        Assert.Contains("Painel do administrador", html);
    }
}
