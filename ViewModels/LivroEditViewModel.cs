using System.ComponentModel.DataAnnotations;

namespace EmprestimosApp.ViewModels
{
    public class LivroEditViewModel
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Título é obrigatório")]
        [StringLength(300)]
        [Display(Name = "Título")]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        [Display(Name = "ISBN")]
        public string ISBN { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Ano de publicação")]
        public int PublishYear { get; set; }

        [Required]
        [Display(Name = "Quantidade total")]
        public int TotalQuantity { get; set; }
    }
}
