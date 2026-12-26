using Emprestimos.Application.Abstracoes;
using Microsoft.EntityFrameworkCore;

namespace Emprestimos.Infrastructure.Persistencia;

public sealed class UnitOfWork(EmprestimosDbContext context) : IUnitOfWork
{
    public async Task<int> SalvarAlteracoesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (EhViolacaoUnicidade(ex))
        {
            throw new ViolacaoUnicidadeException(
                "Já existe um registro com o mesmo valor único.", ex);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConflitoConcorrenciaException(
                "O registro foi alterado por outra operação ao mesmo tempo. Tente novamente.", ex);
        }
    }

    // PostgreSQL: SQLSTATE 23505 (unique_violation). A mensagem nunca é
    // exposta ao usuário; a aplicação traduz para o erro do caso de uso.
    private static bool EhViolacaoUnicidade(DbUpdateException ex) =>
        ex.InnerException is Npgsql.PostgresException { SqlState: "23505" };
}
