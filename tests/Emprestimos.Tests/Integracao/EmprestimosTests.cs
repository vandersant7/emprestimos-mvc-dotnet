using System.Net;
using Emprestimos.Domain.Emprestimos;
using Emprestimos.Domain.Livros;
using Emprestimos.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Emprestimos.Tests.Integracao;

/// <summary>
/// Fluxo de empréstimos pela HTTP: emprestar, renovar, devolver, posse
/// (leitor não acessa empréstimo alheio) e bloqueio por atraso.
/// Leitores novos são registrados por teste para não esbarrar no seed demo
/// (o leitor demo já nasce com empréstimos, inclusive um atrasado).
/// </summary>
public sealed class EmprestimosTests(FabricaAplicacaoWeb fabrica)
    : IClassFixture<FabricaAplicacaoWeb>
{
    private static int _sequencia;

    private static string NovoIsbn()
    {
        string base12 = $"978{Interlocked.Increment(ref _sequencia) + 500_000:D9}";
        int soma = 0;
        for (int i = 0; i < 12; i++)
        {
            soma += (base12[i] - '0') * (i % 2 == 0 ? 1 : 3);
        }

        return base12 + ((10 - soma % 10) % 10);
    }

    private async Task<Livro> SemearLivroAsync(string titulo, int quantidade = 1)
    {
        using IServiceScope escopo = fabrica.Services.CreateScope();
        EmprestimosDbContext contexto =
            escopo.ServiceProvider.GetRequiredService<EmprestimosDbContext>();
        Livro livro = Livro.Criar(
            titulo, "Autor Teste", NovoIsbn(), 2000, "Teste", quantidade, DateTime.UtcNow);
        contexto.Livros.Add(livro);
        await contexto.SaveChangesAsync(TestContext.Current.CancellationToken);
        return livro;
    }

    private async Task<(HttpClient Cliente, string Email)> NovoLeitorAsync()
    {
        string email = $"leitor{Interlocked.Increment(ref _sequencia)}@teste.local";
        HttpClient cliente = fabrica.CriarCliente();
        HttpResponseMessage registro = await AjudanteHttp.RegistrarAsync(
            cliente, email, "LeitorTeste1");
        Assert.Equal(HttpStatusCode.Redirect, registro.StatusCode);
        return (cliente, email);
    }

    private async Task<HttpClient> AdminAsync()
    {
        HttpClient cliente = fabrica.CriarCliente();
        await AjudanteHttp.EntrarAsync(
            cliente, FabricaAplicacaoWeb.AdminEmail, FabricaAplicacaoWeb.AdminSenha);
        return cliente;
    }

    private static async Task<string> HtmlAsync(HttpResponseMessage resposta) =>
        System.Net.WebUtility.HtmlDecode(
            await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

    private async Task<Guid> EmprestimoIdDoLivroAsync(Guid livroId)
    {
        using IServiceScope escopo = fabrica.Services.CreateScope();
        EmprestimosDbContext contexto =
            escopo.ServiceProvider.GetRequiredService<EmprestimosDbContext>();
        return await contexto.Emprestimos
            .Where(e => e.LivroId == livroId)
            .Select(e => e.Id)
            .FirstAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Visitante_NosEmprestimos_RedirecionaParaEntrar()
    {
        HttpClient cliente = fabrica.CriarCliente();

        HttpResponseMessage resposta = await cliente.GetAsync(
            "/Emprestimos", TestContext.Current.CancellationToken);

        AjudanteHttp.GarantirRedirecionamento(resposta, "/Conta/Entrar");
    }

    [Fact]
    public async Task FluxoCompleto_EmprestarRenovarDevolver()
    {
        Livro livro = await SemearLivroAsync("Livro Fluxo Completo");
        (HttpClient leitor, _) = await NovoLeitorAsync();

        // Emprestar a partir da confirmação (botão no catálogo/detalhes).
        HttpResponseMessage emprestado = await AjudanteHttp.PostarFormularioAsync(
            leitor, $"/Emprestimos/Emprestar/{livro.Id}", $"/Emprestimos/Emprestar/{livro.Id}");
        Assert.Equal(HttpStatusCode.Redirect, emprestado.StatusCode);

        string meus = await HtmlAsync(await leitor.GetAsync(
            "/Emprestimos", TestContext.Current.CancellationToken));
        Assert.Contains("Livro Fluxo Completo", meus);
        Assert.Contains("Empréstimo registrado", meus);
        Assert.Contains("Faltam", meus);

        // Catálogo mostra o exemplar indisponível.
        string catalogo = await HtmlAsync(await leitor.GetAsync(
            "/Livros?termo=Livro%20Fluxo%20Completo", TestContext.Current.CancellationToken));
        Assert.Contains("Indisponível", catalogo);

        Guid emprestimoId = await EmprestimoIdDoLivroAsync(livro.Id);

        // Renovar uma vez; a segunda é recusada com aviso.
        HttpResponseMessage renovado = await AjudanteHttp.PostarFormularioAsync(
            leitor, $"/Emprestimos/Renovar/{emprestimoId}", $"/Emprestimos/Renovar/{emprestimoId}");
        Assert.Equal(HttpStatusCode.Redirect, renovado.StatusCode);
        string aposRenovar = await HtmlAsync(await leitor.GetAsync(
            "/Emprestimos", TestContext.Current.CancellationToken));
        Assert.Contains("renovado por mais 14 dias", aposRenovar);

        await AjudanteHttp.PostarFormularioAsync(
            leitor, $"/Emprestimos/Renovar/{emprestimoId}", $"/Emprestimos/Renovar/{emprestimoId}");
        string aposSegunda = await HtmlAsync(await leitor.GetAsync(
            "/Emprestimos", TestContext.Current.CancellationToken));
        Assert.Contains("já utilizou a renovação permitida", aposSegunda);

        // Devolução é do Admin; depois o livro volta ao catálogo como disponível
        // e aparece no histórico do leitor.
        HttpClient admin = await AdminAsync();
        HttpResponseMessage devolvido = await AjudanteHttp.PostarFormularioAsync(
            admin, $"/Emprestimos/Devolver/{emprestimoId}", $"/Emprestimos/Devolver/{emprestimoId}");
        Assert.Equal(HttpStatusCode.Redirect, devolvido.StatusCode);

        string historico = await HtmlAsync(await leitor.GetAsync(
            "/Emprestimos", TestContext.Current.CancellationToken));
        Assert.Contains("Devolvido em", historico);

        string catalogoDepois = await HtmlAsync(await leitor.GetAsync(
            "/Livros?termo=Livro%20Fluxo%20Completo", TestContext.Current.CancellationToken));
        Assert.Contains("Disponível", catalogoDepois);
        Assert.DoesNotContain("Indisponível", catalogoDepois);

        // Segunda devolução: aviso, sem efeito duplicado.
        await AjudanteHttp.PostarFormularioAsync(
            admin, $"/Emprestimos/Devolver/{emprestimoId}", $"/Emprestimos/Devolver/{emprestimoId}");
        string gerencial = await HtmlAsync(await admin.GetAsync(
            "/Emprestimos/Gerencial?situacao=Devolvidos", TestContext.Current.CancellationToken));
        Assert.Contains("já foi devolvido", gerencial);
        Assert.Contains("Livro Fluxo Completo", gerencial);
    }

    [Fact]
    public async Task Leitor_NaoAcessaEmprestimoAlheioNemListaGerencial()
    {
        Livro livro = await SemearLivroAsync("Livro Alheio Teste");
        (HttpClient dono, _) = await NovoLeitorAsync();
        await AjudanteHttp.PostarFormularioAsync(
            dono, $"/Emprestimos/Emprestar/{livro.Id}", $"/Emprestimos/Emprestar/{livro.Id}");
        Guid emprestimoId = await EmprestimoIdDoLivroAsync(livro.Id);

        (HttpClient outro, _) = await NovoLeitorAsync();

        // Renovar empréstimo alheio: 404, sem vazar existência.
        HttpResponseMessage renovar = await outro.GetAsync(
            $"/Emprestimos/Renovar/{emprestimoId}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, renovar.StatusCode);

        // Devolver é só Admin; lista gerencial também.
        HttpResponseMessage devolver = await outro.GetAsync(
            $"/Emprestimos/Devolver/{emprestimoId}", TestContext.Current.CancellationToken);
        AjudanteHttp.GarantirRedirecionamento(devolver, "/Conta/AcessoNegado");

        HttpResponseMessage gerencial = await outro.GetAsync(
            "/Emprestimos/Gerencial", TestContext.Current.CancellationToken);
        AjudanteHttp.GarantirRedirecionamento(gerencial, "/Conta/AcessoNegado");

        // Meus empréstimos do outro não mostra o livro do dono.
        string meus = await HtmlAsync(await outro.GetAsync(
            "/Emprestimos", TestContext.Current.CancellationToken));
        Assert.DoesNotContain("Livro Alheio Teste", meus);
    }

    [Fact]
    public async Task Admin_EmprestaParaLeitorSelecionado()
    {
        Livro livro = await SemearLivroAsync("Livro Admin Para Leitor");
        (HttpClient leitor, string email) = await NovoLeitorAsync();
        HttpClient admin = await AdminAsync();

        string leitorId;
        using (IServiceScope escopo = fabrica.Services.CreateScope())
        {
            EmprestimosDbContext contexto =
                escopo.ServiceProvider.GetRequiredService<EmprestimosDbContext>();
            leitorId = await contexto.Users
                .Where(u => u.Email == email)
                .Select(u => u.Id)
                .FirstAsync(TestContext.Current.CancellationToken);
        }

        HttpResponseMessage resposta = await AjudanteHttp.PostarFormularioAsync(
            admin, $"/Emprestimos/Emprestar/{livro.Id}", $"/Emprestimos/Emprestar/{livro.Id}",
            ("LeitorId", leitorId));
        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Contains("/Emprestimos/Gerencial", resposta.Headers.Location!.ToString());

        string meus = await HtmlAsync(await leitor.GetAsync(
            "/Emprestimos", TestContext.Current.CancellationToken));
        Assert.Contains("Livro Admin Para Leitor", meus);

        string gerencial = await HtmlAsync(await admin.GetAsync(
            "/Emprestimos/Gerencial?situacao=Ativos", TestContext.Current.CancellationToken));
        Assert.Contains("Livro Admin Para Leitor", gerencial);
        Assert.Contains("Maria Leitora", gerencial);
    }

    [Fact]
    public async Task LeitorComAtraso_EhBloqueadoParaNovoEmprestimo()
    {
        (HttpClient leitor, string email) = await NovoLeitorAsync();
        Livro atrasado = await SemearLivroAsync("Livro Atrasado Bloqueio");
        Livro outro = await SemearLivroAsync("Livro Novo Bloqueio");

        using (IServiceScope escopo = fabrica.Services.CreateScope())
        {
            EmprestimosDbContext contexto =
                escopo.ServiceProvider.GetRequiredService<EmprestimosDbContext>();
            string leitorId = await contexto.Users
                .Where(u => u.Email == email)
                .Select(u => u.Id)
                .FirstAsync(TestContext.Current.CancellationToken);
            Livro livro = await contexto.Livros.FirstAsync(
                l => l.Id == atrasado.Id, TestContext.Current.CancellationToken);
            contexto.Emprestimos.Add(
                Emprestimo.Criar(livro, leitorId, DateTime.UtcNow.AddDays(-20)));
            await contexto.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        HttpResponseMessage resposta = await AjudanteHttp.PostarFormularioAsync(
            leitor, $"/Emprestimos/Emprestar/{outro.Id}", $"/Emprestimos/Emprestar/{outro.Id}");
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains("empréstimo atrasado", await HtmlAsync(resposta));

        string meus = await HtmlAsync(await leitor.GetAsync(
            "/Emprestimos", TestContext.Current.CancellationToken));
        Assert.Contains("Atrasado há", meus);
        Assert.DoesNotContain("Livro Novo Bloqueio", meus);
    }

    [Fact]
    public async Task SeedDemo_LeitorDemoTemAtivoPertoDoVencimentoEAtrasado()
    {
        HttpClient leitor = fabrica.CriarCliente();
        await AjudanteHttp.EntrarAsync(
            leitor, FabricaAplicacaoWeb.LeitorEmail, FabricaAplicacaoWeb.LeitorSenha);

        string meus = await HtmlAsync(await leitor.GetAsync(
            "/Emprestimos", TestContext.Current.CancellationToken));

        Assert.Contains("Dom Casmurro", meus);
        Assert.Contains("O Hobbit", meus);
        Assert.Contains("1984", meus);
        Assert.Contains("Atrasado há", meus);
    }
}
