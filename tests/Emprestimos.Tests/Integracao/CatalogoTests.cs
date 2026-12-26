using System.Net;
using Emprestimos.Domain.Emprestimos;
using Emprestimos.Domain.Livros;
using Emprestimos.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Emprestimos.Tests.Integracao;

public sealed class CatalogoTests(FabricaAplicacaoWeb fabrica)
    : IClassFixture<FabricaAplicacaoWeb>
{
    private static readonly DateTime Agora = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
    private static int _sequenciaIsbn;

    private static string NovoIsbn()
    {
        // ISBN-13 válido gerado para os testes (prefixo 978 + sequência).
        string base12 = $"978{Interlocked.Increment(ref _sequenciaIsbn):D9}";
        int soma = 0;
        for (int i = 0; i < 12; i++)
        {
            soma += (base12[i] - '0') * (i % 2 == 0 ? 1 : 3);
        }

        return base12 + ((10 - soma % 10) % 10);
    }

    private async Task<Livro> SemearLivroAsync(
        string titulo, string autor = "Autor Teste", string categoria = "Teste",
        int ano = 2000, int quantidade = 1, bool emprestarTudo = false)
    {
        using IServiceScope escopo = fabrica.Services.CreateScope();
        EmprestimosDbContext contexto =
            escopo.ServiceProvider.GetRequiredService<EmprestimosDbContext>();
        Livro livro = Livro.Criar(
            titulo, autor, NovoIsbn(), ano, categoria, quantidade, Agora);
        contexto.Livros.Add(livro);
        if (emprestarTudo)
        {
            string leitorId = await contexto.Users
                .Where(u => u.Email == FabricaAplicacaoWeb.LeitorEmail)
                .Select(u => u.Id)
                .FirstAsync(TestContext.Current.CancellationToken);
            for (int i = 0; i < quantidade; i++)
            {
                contexto.Emprestimos.Add(Emprestimo.Criar(livro, leitorId, Agora));
            }
        }

        await contexto.SaveChangesAsync(TestContext.Current.CancellationToken);
        return livro;
    }

    private async Task<HttpClient> ClienteLogadoAsync(bool admin)
    {
        HttpClient cliente = fabrica.CriarCliente();
        await AjudanteHttp.EntrarAsync(
            cliente,
            admin ? FabricaAplicacaoWeb.AdminEmail : FabricaAplicacaoWeb.LeitorEmail,
            admin ? FabricaAplicacaoWeb.AdminSenha : FabricaAplicacaoWeb.LeitorSenha);
        return cliente;
    }

    private static async Task<string> HtmlAsync(HttpResponseMessage resposta) =>
        System.Net.WebUtility.HtmlDecode(
            await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

    [Fact]
    public async Task Visitante_NoCatalogo_RedirecionaParaEntrar()
    {
        HttpClient cliente = fabrica.CriarCliente();

        HttpResponseMessage resposta = await cliente.GetAsync(
            "/Livros", TestContext.Current.CancellationToken);

        AjudanteHttp.GarantirRedirecionamento(resposta, "/Conta/Entrar");
    }

    [Fact]
    public async Task Busca_SemAcentoECaixa_EncontraPorTituloEAutor()
    {
        await SemearLivroAsync("Memórias Póstumas de Brás Cubas", "Machado de Assis");
        HttpClient cliente = await ClienteLogadoAsync(admin: false);

        string porTitulo = await HtmlAsync(await cliente.GetAsync(
            "/Livros?termo=memorias%20postumas", TestContext.Current.CancellationToken));
        string porAutor = await HtmlAsync(await cliente.GetAsync(
            "/Livros?termo=MACHADO", TestContext.Current.CancellationToken));

        Assert.Contains("Memórias Póstumas de Brás Cubas", porTitulo);
        Assert.Contains("Memórias Póstumas de Brás Cubas", porAutor);
    }

    [Fact]
    public async Task Filtro_CategoriaEDisponibilidade()
    {
        await SemearLivroAsync("Livro Disponível Filtro", categoria: "FiltroTeste");
        await SemearLivroAsync(
            "Livro Esgotado Filtro", categoria: "FiltroTeste", emprestarTudo: true);
        HttpClient cliente = await ClienteLogadoAsync(admin: false);

        string disponiveis = await HtmlAsync(await cliente.GetAsync(
            "/Livros?categoria=FiltroTeste&disponibilidade=Disponiveis",
            TestContext.Current.CancellationToken));
        string indisponiveis = await HtmlAsync(await cliente.GetAsync(
            "/Livros?categoria=FiltroTeste&disponibilidade=Indisponiveis",
            TestContext.Current.CancellationToken));

        Assert.Contains("Livro Disponível Filtro", disponiveis);
        Assert.DoesNotContain("Livro Esgotado Filtro", disponiveis);
        Assert.Contains("Livro Esgotado Filtro", indisponiveis);
        Assert.DoesNotContain("Livro Disponível Filtro", indisponiveis);
    }

    [Fact]
    public async Task Paginacao_DivideResultados()
    {
        for (int i = 1; i <= 15; i++)
        {
            await SemearLivroAsync($"Livro Paginado {i:D2}", categoria: "PaginacaoTeste");
        }

        HttpClient cliente = await ClienteLogadoAsync(admin: false);
        string pagina1 = await HtmlAsync(await cliente.GetAsync(
            "/Livros?categoria=PaginacaoTeste&pagina=1", TestContext.Current.CancellationToken));
        string pagina2 = await HtmlAsync(await cliente.GetAsync(
            "/Livros?categoria=PaginacaoTeste&pagina=2", TestContext.Current.CancellationToken));

        Assert.Contains("15 livro(s)", pagina1);
        Assert.Contains("Livro Paginado 01", pagina1);
        Assert.DoesNotContain("Livro Paginado 15", pagina1);
        Assert.Contains("Livro Paginado 15", pagina2);
        Assert.Contains("Página 2 de 2", pagina2);
    }

    [Fact]
    public async Task Ordenacao_PorAnoMaisRecentesPrimeiro()
    {
        await SemearLivroAsync("Livro Antigo Ordem", categoria: "OrdemTeste", ano: 1900);
        await SemearLivroAsync("Livro Novo Ordem", categoria: "OrdemTeste", ano: 2020);
        HttpClient cliente = await ClienteLogadoAsync(admin: false);

        string html = await HtmlAsync(await cliente.GetAsync(
            "/Livros?categoria=OrdemTeste&ordenacao=AnoPublicacao",
            TestContext.Current.CancellationToken));

        Assert.True(
            html.IndexOf("Livro Novo Ordem", StringComparison.Ordinal)
            < html.IndexOf("Livro Antigo Ordem", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Leitor_BarradoNaGestaoENaoVeBotoes()
    {
        Livro livro = await SemearLivroAsync("Livro Gestao Leitor");
        HttpClient cliente = await ClienteLogadoAsync(admin: false);

        HttpResponseMessage criar = await cliente.GetAsync(
            "/Livros/Criar", TestContext.Current.CancellationToken);
        AjudanteHttp.GarantirRedirecionamento(criar, "/Conta/AcessoNegado");

        HttpResponseMessage editar = await cliente.GetAsync(
            $"/Livros/Editar/{livro.Id}", TestContext.Current.CancellationToken);
        AjudanteHttp.GarantirRedirecionamento(editar, "/Conta/AcessoNegado");

        string catalogo = await HtmlAsync(await cliente.GetAsync(
            "/Livros?termo=Livro%20Gestao%20Leitor", TestContext.Current.CancellationToken));
        Assert.Contains("Livro Gestao Leitor", catalogo);
        Assert.DoesNotContain("Novo livro", catalogo);
    }

    [Fact]
    public async Task Admin_CrudCompleto()
    {
        HttpClient cliente = await ClienteLogadoAsync(admin: true);
        string isbn = NovoIsbn();

        HttpResponseMessage criado = await AjudanteHttp.PostarFormularioAsync(
            cliente, "/Livros/Criar", "/Livros/Criar",
            ("Titulo", "Livro Crud Admin"), ("Autor", "Autora Crud"),
            ("Isbn", isbn), ("AnoPublicacao", "2010"),
            ("Categoria", "CrudTeste"), ("QuantidadeTotal", "2"));
        Assert.Equal(HttpStatusCode.Redirect, criado.StatusCode);
        string detalhesUrl = criado.Headers.Location!.ToString();
        Assert.Contains("/Livros/Detalhes/", detalhesUrl);

        string detalhes = await HtmlAsync(await cliente.GetAsync(
            detalhesUrl, TestContext.Current.CancellationToken));
        Assert.Contains("Livro Crud Admin", detalhes);
        Assert.Contains("2010", detalhes);
        Assert.Contains("Histórico de empréstimos", detalhes);

        string id = detalhesUrl.Split('/').Last();
        HttpResponseMessage editado = await AjudanteHttp.PostarFormularioAsync(
            cliente, $"/Livros/Editar/{id}", $"/Livros/Editar/{id}",
            ("Titulo", "Livro Crud Editado"), ("Autor", "Autora Crud"),
            ("Isbn", isbn), ("AnoPublicacao", "2011"),
            ("Categoria", "CrudTeste"), ("QuantidadeTotal", "3"));
        Assert.Equal(HttpStatusCode.Redirect, editado.StatusCode);

        string detalhesEditado = await HtmlAsync(await cliente.GetAsync(
            detalhesUrl, TestContext.Current.CancellationToken));
        Assert.Contains("Livro Crud Editado", detalhesEditado);
        Assert.Contains("2011", detalhesEditado);

        HttpResponseMessage excluido = await AjudanteHttp.PostarFormularioAsync(
            cliente, $"/Livros/Excluir/{id}", $"/Livros/Excluir/{id}");
        Assert.Equal(HttpStatusCode.Redirect, excluido.StatusCode);

        HttpResponseMessage detalhesExcluido = await cliente.GetAsync(
            detalhesUrl, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, detalhesExcluido.StatusCode);

        string catalogo = await HtmlAsync(await cliente.GetAsync(
            "/Livros?termo=Livro%20Crud%20Editado", TestContext.Current.CancellationToken));
        Assert.Contains("Nenhum livro encontrado", catalogo);
    }

    [Fact]
    public async Task Admin_IsbnDuplicadoOuInvalido_MostraErroAmigavel()
    {
        Livro existente = await SemearLivroAsync("Livro Isbn Original");
        HttpClient cliente = await ClienteLogadoAsync(admin: true);

        HttpResponseMessage duplicado = await AjudanteHttp.PostarFormularioAsync(
            cliente, "/Livros/Criar", "/Livros/Criar",
            ("Titulo", "Outro Livro"), ("Autor", "Outro Autor"),
            ("Isbn", existente.Isbn.Valor), ("AnoPublicacao", "2000"),
            ("Categoria", "Teste"), ("QuantidadeTotal", "1"));
        Assert.Equal(HttpStatusCode.OK, duplicado.StatusCode);
        Assert.Contains("Já existe um livro no catálogo com este ISBN",
            await HtmlAsync(duplicado));

        HttpResponseMessage invalido = await AjudanteHttp.PostarFormularioAsync(
            cliente, "/Livros/Criar", "/Livros/Criar",
            ("Titulo", "Outro Livro"), ("Autor", "Outro Autor"),
            ("Isbn", "9788535902770"), ("AnoPublicacao", "2000"),
            ("Categoria", "Teste"), ("QuantidadeTotal", "1"));
        Assert.Equal(HttpStatusCode.OK, invalido.StatusCode);
        Assert.Contains("ISBN-10 ou ISBN-13 válido", await HtmlAsync(invalido));
    }

    [Fact]
    public async Task Admin_ExcluirComEmprestimoAtivo_EhRecusado()
    {
        Livro livro = await SemearLivroAsync(
            "Livro Com Emprestimo Ativo", emprestarTudo: true);
        HttpClient cliente = await ClienteLogadoAsync(admin: true);

        HttpResponseMessage resposta = await AjudanteHttp.PostarFormularioAsync(
            cliente, $"/Livros/Excluir/{livro.Id}", $"/Livros/Excluir/{livro.Id}");
        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);

        string detalhes = await HtmlAsync(await cliente.GetAsync(
            resposta.Headers.Location!.ToString(), TestContext.Current.CancellationToken));
        Assert.Contains("empréstimo ativo", detalhes);
        Assert.Contains("Livro Com Emprestimo Ativo", detalhes);
    }
}
