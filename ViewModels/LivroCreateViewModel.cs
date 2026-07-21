using System.ComponentModel.DataAnnotations;

namespace EmprestimosApp.ViewModels
{
    public class LivroCreateViewModel
    {
        [Required(ErrorMessage = "Título é obrigatório")]
        [StringLength(300)]
        [Display(Name = "Título")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "ISBN é obrigatório")]
        [StringLength(20)]
        [Display(Name = "ISBN")]
        public string ISBN { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ano de publicação é obrigatório")]
        [Range(1500, 2100, ErrorMessage = "Ano inválido")]
        [Display(Name = "Ano de publicação")]
        public int PublishYear { get; set; }

        [Required(ErrorMessage = "Quantidade total é obrigatória")]
        [Range(1, 100, ErrorMessage = "Quantidade inválida")]
        [Display(Name = "Quantidade total")]
        public int TotalQuantity { get; set; }
    }
}
