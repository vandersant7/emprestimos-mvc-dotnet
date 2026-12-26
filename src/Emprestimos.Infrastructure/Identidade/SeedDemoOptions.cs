namespace Emprestimos.Infrastructure.Identidade;

/// <summary>
/// Contas de demonstração, criadas apenas quando o seed demo está ligado
/// (desenvolvimento ou docker compose de demonstração). As senhas vêm de
/// configuração/ambiente (ex.: SeedDemo__AdminSenha); sem elas, nenhuma
/// conta demo é criada.
/// </summary>
public sealed class SeedDemoOptions
{
    public const string Secao = "SeedDemo";

    public string AdminEmail { get; set; } = "admin@emprestimos.local";
    public string? AdminSenha { get; set; }
    public string LeitorEmail { get; set; } = "leitor@emprestimos.local";
    public string? LeitorSenha { get; set; }

    public bool Configurado =>
        !string.IsNullOrWhiteSpace(AdminEmail) &&
        !string.IsNullOrWhiteSpace(AdminSenha) &&
        !string.IsNullOrWhiteSpace(LeitorEmail) &&
        !string.IsNullOrWhiteSpace(LeitorSenha);
}
