namespace Emprestimos.Application.Abstracoes;

/// <summary>
/// Confirma as alterações dos repositórios numa única transação.
/// Conflito de concorrência é sinalizado com <see cref="ConflitoConcorrenciaException"/>.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SalvarAlteracoesAsync(CancellationToken cancellationToken = default);
}

/// <summary>Outro usuário alterou o mesmo registro ao mesmo tempo (ex.: último exemplar).</summary>
public sealed class ConflitoConcorrenciaException(string mensagem, Exception? innerException = null)
    : Exception(mensagem, innerException);
