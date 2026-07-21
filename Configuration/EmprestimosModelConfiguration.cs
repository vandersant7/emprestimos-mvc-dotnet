using EmprestimosApp.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmprestimosApp.Configuration
{
    public class EmprestimosModelConfiguration : IEntityTypeConfiguration<EmprestimosModel>
    {
        public void Configure(EntityTypeBuilder<EmprestimosModel> bd)
        {
            bd.HasKey(e => e.Id);

            bd.Property(e => e.Recebedor).IsRequired().HasMaxLength(200);
            bd.Property(e => e.Fornecedor).IsRequired().HasMaxLength(200);
            bd.Property(e => e.DataUltimaAtualizacao).IsRequired();

                      
        }
    }
}
