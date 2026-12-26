using Emprestimos.Application.Dashboard;

namespace Emprestimos.Web.Models;

/// <summary>Dashboard gerencial do Admin (indicadores reais do banco).</summary>
public sealed class AdminDashboardViewModel
{
    public required string Nome { get; init; }
    public required DashboardAdminDto Dashboard { get; init; }
}

/// <summary>Área do leitor com o resumo dos próprios empréstimos.</summary>
public sealed class MinhaAreaViewModel
{
    public required string Nome { get; init; }
    public required IReadOnlyCollection<string> Papeis { get; init; }
    public required bool EhAdmin { get; init; }
    public required ResumoLeitorDto Resumo { get; init; }
}

/// <summary>Página inicial: apresentação para visitante, atalhos para autenticado.</summary>
public sealed class HomeViewModel
{
    public required bool Autenticado { get; init; }
    public string? Nome { get; init; }
    public required bool EhAdmin { get; init; }
}
