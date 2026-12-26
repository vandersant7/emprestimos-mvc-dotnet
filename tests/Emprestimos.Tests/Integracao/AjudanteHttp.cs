using System.Net;
using System.Text.RegularExpressions;

namespace Emprestimos.Tests.Integracao;

/// <summary>Extrai o token anti-forgery dos formulários e posta como um navegador.</summary>
public static partial class AjudanteHttp
{
    public static async Task<string> ObterTokenAsync(HttpClient cliente, string url)
    {
        string html = await cliente.GetStringAsync(url);
        Match correspondencia = TokenRegex().Match(html);
        Assert.True(correspondencia.Success, $"Token anti-forgery não encontrado em {url}.");
        return correspondencia.Groups[1].Value;
    }

    public static async Task<HttpResponseMessage> PostarFormularioAsync(
        HttpClient cliente, string urlFormulario, string urlPost,
        params (string Nome, string Valor)[] campos)
    {
        string token = await ObterTokenAsync(cliente, urlFormulario);
        var dados = campos
            .Select(c => new KeyValuePair<string, string>(c.Nome, c.Valor))
            .Append(new KeyValuePair<string, string>("__RequestVerificationToken", token));
        return await cliente.PostAsync(urlPost, new FormUrlEncodedContent(dados));
    }

    public static async Task<HttpResponseMessage> EntrarAsync(
        HttpClient cliente, string email, string senha, string? returnUrl = null)
    {
        var campos = new List<(string, string)>
        {
            ("Email", email),
            ("Senha", senha),
            ("LembrarDeMim", "false"),
        };
        if (returnUrl is not null)
        {
            campos.Add(("ReturnUrl", returnUrl));
        }

        return await PostarFormularioAsync(cliente, "/Conta/Entrar", "/Conta/Entrar", [.. campos]);
    }

    public static async Task<HttpResponseMessage> RegistrarAsync(
        HttpClient cliente, string email, string senha)
    {
        return await PostarFormularioAsync(
            cliente, "/Conta/Registrar", "/Conta/Registrar",
            ("Nome", "Maria"),
            ("Sobrenome", "Leitora"),
            ("Email", email),
            ("Senha", senha),
            ("ConfirmarSenha", senha));
    }

    public static void GarantirRedirecionamento(HttpResponseMessage resposta, string trechoEsperado)
    {
        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        string local = resposta.Headers.Location?.ToString() ?? string.Empty;
        Assert.Contains(trechoEsperado, local);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex TokenRegex();
}
