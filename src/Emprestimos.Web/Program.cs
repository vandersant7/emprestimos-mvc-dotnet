using Emprestimos.Application;
using Emprestimos.Application.Abstracoes;
using Emprestimos.Infrastructure;
using Emprestimos.Infrastructure.Identidade;
using Emprestimos.Web.Seguranca;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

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

// Políticas de autorização reutilizáveis pelas próximas etapas.
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(PoliticasAutorizacao.SomenteAdmin,
        politica => politica.RequireRole(Papeis.Admin))
    .AddPolicy(PoliticasAutorizacao.LeitorOuAdmin,
        politica => politica.RequireRole(Papeis.Leitor, Papeis.Admin));

bool desenvolvimento = builder.Environment.IsDevelopment();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Conta/Entrar";
    options.LogoutPath = "/Conta/Sair";
    options.AccessDeniedPath = "/Conta/AcessoNegado";
    options.Cookie.Name = "Emprestimos.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    // Em desenvolvimento (http local) o cookie acompanha o esquema;
    // fora dele, só trafega em HTTPS.
    options.Cookie.SecurePolicy = desenvolvimento
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

WebApplication app = builder.Build();

// Migrations (desenvolvimento), papéis e contas demo configuradas.
if (builder.Configuration.GetValue("Inicializacao:Executar", true))
{
    using IServiceScope escopo = app.Services.CreateScope();
    InicializadorBancoDados inicializador =
        escopo.ServiceProvider.GetRequiredService<InicializadorBancoDados>();
    await inicializador.ExecutarAsync(desenvolvimento);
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

app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

// Visível para os testes de integração (WebApplicationFactory).
public partial class Program
{
}
