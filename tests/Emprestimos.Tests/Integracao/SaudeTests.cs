using System.Net;

namespace Emprestimos.Tests.Integracao;

/// <summary>Endpoint /health usado pelo Docker/compose: anônimo e sem detalhe.</summary>
public sealed class SaudeTests : IClassFixture<FabricaAplicacaoWeb>
{
    private readonly FabricaAplicacaoWeb _fabrica;

    public SaudeTests(FabricaAplicacaoWeb fabrica) => _fabrica = fabrica;

    [Fact]
    public async Task Health_Visitante_RetornaOkSemDetalhe()
    {
        using HttpClient cliente = _fabrica.CriarCliente();

        using HttpResponseMessage resposta = await cliente.GetAsync(
            "/health", TestContext.Current.CancellationToken);
        string corpo = await resposta.Content.ReadAsStringAsync(
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("ok", corpo);
    }
}
