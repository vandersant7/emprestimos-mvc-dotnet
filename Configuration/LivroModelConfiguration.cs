using EmprestimosApp.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmprestimosApp.Configuration
{
    public class LivroModelConfiguration : IEntityTypeConfiguration<LivroModel>
    {
        public void Configure(EntityTypeBuilder<LivroModel> bd)
        {
            bd.HasKey(l => l.Id);

            bd.Property(l => l.CreatedAt).IsRequired();
            bd.Property(l => l.Title).IsRequired().HasMaxLength(300);
            bd.Property(l => l.ISBN).IsRequired().HasMaxLength(20);
            bd.Property(l => l.PublishYear).IsRequired();
            bd.Property(l => l.TotalQuantity).IsRequired();
            bd.Property(l => l.AvailableQuantity).IsRequired();
            bd.Property(l => l.CreatedAt).IsRequired();
            bd.Property(l => l.UpdatedAt).IsRequired();
            bd.Property(l => l.IsDeleted).IsRequired();

            bd.HasMany(l => l.Emprestimos)
                .WithOne(e => e.LivroEmprestado)
                .HasForeignKey(e => e.LivroId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            bd.HasIndex(l => l.Id);
        }
    }
}
