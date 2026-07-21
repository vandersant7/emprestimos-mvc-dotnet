using System.ComponentModel.DataAnnotations;

namespace EmprestimosApp.Models;

public class LoginModel
{
    [Required(ErrorMessage = "Informe o e-mail")]
    [Display(Name = "E-mail")]
    [EmailAddress(ErrorMessage = "E-mail inválido")]
    public string Email { get; set; }

    [Required(ErrorMessage = "Informe a senha")]
    [Display(Name = "Senha")]
    [DataType(DataType.Password)]
    public string Senha { get; set; }
}
