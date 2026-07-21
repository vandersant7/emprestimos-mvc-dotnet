using EmprestimosApp.Models;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace EmprestimosApp.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
            base.OnModelCreating(modelBuilder);

        }
        public DbSet<EmprestimosModel> Emprestimos { get; set; }
        public DbSet<LivroModel> Livros { get; set; }
        public DbSet<UsuarioModel> Usuarios { get; set; }

    }
}
