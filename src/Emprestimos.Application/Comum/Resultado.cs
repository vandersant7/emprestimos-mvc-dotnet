using Emprestimos.Domain.Comum;

namespace Emprestimos.Application.Comum;

/// <summary>Erro esperado de um caso de uso, com código estável e mensagem para o usuário.</summary>
public sealed record ErroAplicacao(string Codigo, string Mensagem)
{
    public static ErroAplicacao De(ErroDominio erro) => new(erro.Codigo, erro.Mensagem);
}

/// <summary>
/// Resultado tipado de caso de uso: falha de regra é retorno, não exceção.
/// Exceção fica para o inesperado (infraestrutura, bug).
/// </summary>
public class Resultado
{
    protected Resultado(bool sucesso, ErroAplicacao? erro)
    {
        Sucesso = sucesso;
        Erro = erro;
    }

    public bool Sucesso { get; }
    public bool Falha => !Sucesso;
    public ErroAplicacao? Erro { get; }

    public static Resultado Ok() => new(true, null);

    public static Resultado Falhar(ErroAplicacao erro) =>
        new(false, erro ?? throw new ArgumentNullException(nameof(erro)));

    public static Resultado Falhar(string codigo, string mensagem) =>
        Falhar(new ErroAplicacao(codigo, mensagem));
}

public sealed class Resultado<T> : Resultado
{
    private Resultado(bool sucesso, T? valor, ErroAplicacao? erro) : base(sucesso, erro) =>
        Valor = valor;

    public T? Valor { get; }

    public static Resultado<T> Ok(T valor) => new(true, valor, null);

    public static new Resultado<T> Falhar(ErroAplicacao erro) =>
        new(false, default, erro ?? throw new ArgumentNullException(nameof(erro)));

    public static new Resultado<T> Falhar(string codigo, string mensagem) =>
        Falhar(new ErroAplicacao(codigo, mensagem));
}
