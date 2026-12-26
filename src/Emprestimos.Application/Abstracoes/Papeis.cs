namespace Emprestimos.Application.Abstracoes;

/// <summary>Papéis de acesso do sistema, usados por autorização e seed.</summary>
public static class Papeis
{
    public const string Admin = "Admin";
    public const string Leitor = "Leitor";
}

/// <summary>Políticas de autorização nomeadas, reutilizáveis entre controllers.</summary>
public static class PoliticasAutorizacao
{
    public const string SomenteAdmin = "SomenteAdmin";
    public const string LeitorOuAdmin = "LeitorOuAdmin";
}
