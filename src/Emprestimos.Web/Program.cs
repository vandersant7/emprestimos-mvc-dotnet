using Emprestimos.Application;
using Emprestimos.Application.Abstracoes;
using Emprestimos.Infrastructure;
using Emprestimos.Infrastructure.Identidade;
using Emprestimos.Infrastructure.Persistencia;
using Emprestimos.Web.Seguranca;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Modo healthcheck do contêiner: `dotnet Emprestimos.Web.dll --healthcheck`
// consulta o /health local e sai com 0 (saudável) ou 1, sem subir a aplicação.
// Evita instalar curl/wget na imagem de runtime só para o HEALTHCHECK.
if (args.Contains("--healthcheck"))
{
    string url = Environment.GetEnvironmentVariable("HEALTHCHECK_URL")
        ?? "http://127.0.0.1:8080/health";
    try
    {
        // Sem proxy: é sempre o endereço local do próprio contêiner.
        using HttpClient cliente = new(new HttpClientHandler { UseProxy = false })
        {
            Timeout = TimeSpan.FromSeconds(5),
        };
        using HttpResponseMessage resposta = await cliente.GetAsync(url);
        return resposta.IsSuccessStatusCode ? 0 : 1;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"healthcheck falhou: {ex.Message}");
        return 1;
    }
}

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Anti-forgery em todos os POSTs, sem depender de lembrar o atributo.
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioAtual, UsuarioAtual>();

string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' não configurada. " +
        "Defina em appsettings.Development.json ou na variável de ambiente " +
        "ConnectionStrings__DefaultConnection.");
builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);
builder.Services.Configure<SeedDemoOptions>(
    builder.Configuration.GetSection(SeedDemoOptions.Secao));

// Chaves de Data Protection persistidas quando um caminho é configurado
// (no docker compose, um volume): sem isso, reiniciar o contêiner
// invalidaria os cookies de login emitidos antes.
string? caminhoChaves = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(caminhoChaves))
{
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(caminhoChaves))
        .SetApplicationName("Emprestimos");
}

// Políticas de autorização reutilizáveis pelas próximas etapas.
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(PoliticasAutorizacao.SomenteAdmin,
        politica => politica.RequireRole(Papeis.Admin))
    .AddPolicy(PoliticasAutorizacao.LeitorOuAdmin,
        politica => politica.RequireRole(Papeis.Leitor, Papeis.Admin));

bool desenvolvimento = builder.Environment.IsDevelopment();
// Por padrão o cookie só trafega em HTTPS fora de desenvolvimento. A
// demonstração local via docker compose (http em localhost) desliga isso
// explicitamente com Cookie__ExigirHttps=false; produção real mantém true.
bool exigirHttpsNoCookie =
    builder.Configuration.GetValue<bool?>("Cookie:ExigirHttps") ?? !desenvolvimento;
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Conta/Entrar";
    options.LogoutPath = "/Conta/Sair";
    options.AccessDeniedPath = "/Conta/AcessoNegado";
    options.Cookie.Name = "Emprestimos.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = exigirHttpsNoCookie
        ? CookieSecurePolicy.Always
        : CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

WebApplication app = builder.Build();

// Inicialização do banco: papéis sempre; migrations e seed de demonstração
// ligados por padrão só em desenvolvimento. O docker compose de demonstração
// liga os dois explicitamente (Inicializacao__AplicarMigrations e
// Inicializacao__SeedDemo); em produção real, migrations são aplicadas no
// deploy e o seed demo nunca roda.
if (builder.Configuration.GetValue("Inicializacao:Executar", true))
{
    bool aplicarMigrations =
        builder.Configuration.GetValue<bool?>("Inicializacao:AplicarMigrations")
        ?? desenvolvimento;
    bool seedDemo =
        builder.Configuration.GetValue<bool?>("Inicializacao:SeedDemo")
        ?? desenvolvimento;
    using IServiceScope escopo = app.Services.CreateScope();
    InicializadorBancoDados inicializador =
        escopo.ServiceProvider.GetRequiredService<InicializadorBancoDados>();
    await inicializador.ExecutarAsync(aplicarMigrations, seedDemo);
}

if (!desenvolvimento)
{
    app.UseExceptionHandler("/Home/Erro");
    app.UseHsts();
}

// Cabeçalhos de segurança básicos em toda resposta.
app.Use(async (contexto, proximo) =>
{
    contexto.Response.Headers["X-Content-Type-Options"] = "nosniff";
    contexto.Response.Headers["X-Frame-Options"] = "DENY";
    contexto.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    contexto.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    contexto.Response.Headers["Content-Security-Policy"] =
        "default-src 'self'; img-src 'self' data:; style-src 'self'; " +
        "script-src 'self'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
    await proximo();
});

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Saúde da aplicação para orquestradores/compose: só diz ok ou não,
// sem detalhe de banco, versão ou configuração.
app.MapGet("/health", async (EmprestimosDbContext contexto, CancellationToken cancellationToken) =>
    {
        try
        {
            bool bancoAcessivel = await contexto.Database.CanConnectAsync(cancellationToken);
            return bancoAcessivel
                ? Results.Text("ok")
                : Results.Text("indisponivel", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        catch (Exception)
        {
            return Results.Text("indisponivel", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    })
    .AllowAnonymous();

app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
return 0;

// Visível para os testes de integração (WebApplicationFactory).
public partial class Program
{
}
