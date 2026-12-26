using Emprestimos.Infrastructure.Identidade;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Emprestimos.Infrastructure.Persistencia.Configuracoes;

/// <summary>
/// Mapeia as tabelas do Identity para o mesmo padrão snake_case do restante
/// do banco, em vez dos nomes AspNet* padrão.
/// </summary>
public static class IdentidadeConfiguration
{
    public static void Configurar(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UsuarioAplicacao>(builder =>
        {
            builder.ToTable("usuarios");
            builder.Property(u => u.Id).HasColumnName("id");
            builder.Property(u => u.UserName).HasColumnName("nome_usuario");
            builder.Property(u => u.NormalizedUserName).HasColumnName("nome_usuario_normalizado");
            builder.Property(u => u.Email).HasColumnName("email");
            builder.Property(u => u.NormalizedEmail).HasColumnName("email_normalizado");
            builder.Property(u => u.EmailConfirmed).HasColumnName("email_confirmado");
            builder.Property(u => u.PasswordHash).HasColumnName("senha_hash");
            builder.Property(u => u.SecurityStamp).HasColumnName("selo_seguranca");
            builder.Property(u => u.ConcurrencyStamp).HasColumnName("selo_concorrencia");
            builder.Property(u => u.PhoneNumber).HasColumnName("telefone");
            builder.Property(u => u.PhoneNumberConfirmed).HasColumnName("telefone_confirmado");
            builder.Property(u => u.TwoFactorEnabled).HasColumnName("dois_fatores_habilitado");
            builder.Property(u => u.LockoutEnd).HasColumnName("bloqueio_ate");
            builder.Property(u => u.LockoutEnabled).HasColumnName("bloqueio_habilitado");
            builder.Property(u => u.AccessFailedCount).HasColumnName("tentativas_falhas");
            builder.Property(u => u.Nome).HasColumnName("nome")
                .HasMaxLength(UsuarioAplicacao.NomeTamanhoMaximo).IsRequired();
            builder.Property(u => u.Sobrenome).HasColumnName("sobrenome")
                .HasMaxLength(UsuarioAplicacao.NomeTamanhoMaximo).IsRequired();

            builder.HasIndex(u => u.NormalizedUserName).IsUnique()
                .HasDatabaseName("ix_usuarios_nome_usuario_normalizado");
            // E-mail único também no banco, não só na validação do Identity.
            builder.HasIndex(u => u.NormalizedEmail).IsUnique()
                .HasDatabaseName("ix_usuarios_email_normalizado");
        });

        modelBuilder.Entity<IdentityRole>(builder =>
        {
            builder.ToTable("papeis");
            builder.Property(r => r.Id).HasColumnName("id");
            builder.Property(r => r.Name).HasColumnName("nome");
            builder.Property(r => r.NormalizedName).HasColumnName("nome_normalizado");
            builder.Property(r => r.ConcurrencyStamp).HasColumnName("selo_concorrencia");
            builder.HasIndex(r => r.NormalizedName).IsUnique()
                .HasDatabaseName("ix_papeis_nome_normalizado");
        });

        modelBuilder.Entity<IdentityUserRole<string>>(builder =>
        {
            builder.ToTable("usuario_papeis");
            builder.Property(r => r.UserId).HasColumnName("usuario_id");
            builder.Property(r => r.RoleId).HasColumnName("papel_id");
        });

        modelBuilder.Entity<IdentityUserClaim<string>>(builder =>
        {
            builder.ToTable("usuario_reivindicacoes");
            builder.Property(c => c.Id).HasColumnName("id");
            builder.Property(c => c.UserId).HasColumnName("usuario_id");
            builder.Property(c => c.ClaimType).HasColumnName("tipo");
            builder.Property(c => c.ClaimValue).HasColumnName("valor");
        });

        modelBuilder.Entity<IdentityUserLogin<string>>(builder =>
        {
            builder.ToTable("usuario_logins");
            builder.Property(l => l.LoginProvider).HasColumnName("provedor");
            builder.Property(l => l.ProviderKey).HasColumnName("chave_provedor");
            builder.Property(l => l.ProviderDisplayName).HasColumnName("nome_exibicao_provedor");
            builder.Property(l => l.UserId).HasColumnName("usuario_id");
        });

        modelBuilder.Entity<IdentityRoleClaim<string>>(builder =>
        {
            builder.ToTable("papel_reivindicacoes");
            builder.Property(c => c.Id).HasColumnName("id");
            builder.Property(c => c.RoleId).HasColumnName("papel_id");
            builder.Property(c => c.ClaimType).HasColumnName("tipo");
            builder.Property(c => c.ClaimValue).HasColumnName("valor");
        });

        modelBuilder.Entity<IdentityUserToken<string>>(builder =>
        {
            builder.ToTable("usuario_tokens");
            builder.Property(t => t.UserId).HasColumnName("usuario_id");
            builder.Property(t => t.LoginProvider).HasColumnName("provedor");
            builder.Property(t => t.Name).HasColumnName("nome");
            builder.Property(t => t.Value).HasColumnName("valor");
        });
    }
}
