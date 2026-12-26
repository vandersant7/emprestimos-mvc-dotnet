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
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConflitoConcorrenciaException(
                "O registro foi alterado por outra operação ao mesmo tempo. Tente novamente.", ex);
        }
    }
}
