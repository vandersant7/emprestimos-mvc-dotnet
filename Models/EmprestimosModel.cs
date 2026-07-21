namespace EmprestimosApp.Models
{
    public class EmprestimosModel
    {
        public int Id { get; set; }
        public string Recebedor { get; set; } = null!;
        public string Fornecedor { get; set; } = null!;
        public DateTime DataUltimaAtualizacao { get; set; } = DateTime.Now;
        
        public Guid LivroId { get; set; }
        public LivroModel LivroEmprestado { get; set; } = null!;
    }
}
