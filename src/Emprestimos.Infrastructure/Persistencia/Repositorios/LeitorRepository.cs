using Emprestimos.Application.Abstracoes;
using Emprestimos.Application.Emprestimos;
using Microsoft.EntityFrameworkCore;

namespace Emprestimos.Infrastructure.Persistencia.Repositorios;

/// <summary>Leitores (papel Leitor) para o Admin registrar empréstimos.</summary>
public sealed class LeitorRepository(EmprestimosDbContext context) : ILeitorRepository
{
    public async Task<IReadOnlyList<LeitorOpcaoDto>> ListarLeitoresAsync(
        CancellationToken cancellationToken = default)
    {
        var leitores = await (
            from usuario in context.Users.AsNoTracking()
            join usuarioPapel in context.UserRoles on usuario.Id equals usuarioPapel.UserId
            join papel in context.Roles on usuarioPapel.RoleId equals papel.Id
            where papel.Name == Papeis.Leitor
            orderby usuario.Nome, usuario.Sobrenome
            select new { usuario.Id, usuario.Nome, usuario.Sobrenome, usuario.Email })
            .ToListAsync(cancellationToken);

        return leitores
            .Select(u => new LeitorOpcaoDto(
                u.Id, $"{u.Nome} {u.Sobrenome}".Trim(), u.Email ?? string.Empty))
            .ToList();
    }

    public Task<bool> EhLeitorAsync(
        string usuarioId, CancellationToken cancellationToken = default) =>
        (from usuarioPapel in context.UserRoles
         join papel in context.Roles on usuarioPapel.RoleId equals papel.Id
         where usuarioPapel.UserId == usuarioId && papel.Name == Papeis.Leitor
         select usuarioPapel)
        .AnyAsync(cancellationToken);
}
