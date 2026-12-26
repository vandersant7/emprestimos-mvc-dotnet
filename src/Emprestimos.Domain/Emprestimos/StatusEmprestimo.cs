namespace Emprestimos.Domain.Emprestimos;

public enum StatusEmprestimo
{
    Ativo = 1,
    Devolvido = 2,
}

/// <summary>Regras de empréstimo aprovadas para o sistema.</summary>
public static class RegrasEmprestimo
{
    public const int PrazoDias = 14;
    public const int MaximoRenovacoes = 1;
    public const int LimiteAtivosPorLeitor = 3;
}
