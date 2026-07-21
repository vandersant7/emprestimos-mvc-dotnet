using System.ComponentModel.DataAnnotations;

namespace EmprestimosApp.Models;

public class RegistrarModel
{
    [Required(ErrorMessage = "Informe o nome")]
    [Display(Name = "Nome")]
    public string Nome { get; set; }

    [Required(ErrorMessage = "Informe o sobrenome")]
    [Display(Name = "Sobrenome")]
    public string Sobrenome { get; set; }

    [Required(ErrorMessage = "Informe o e-mail")]
    [EmailAddress(ErrorMessage = "E-mail inválido")]
    [Display(Name = "E-mail")]
    public string Email { get; set; }

    [Required(ErrorMessage = "Informe a senha")]
    [MinLength(6, ErrorMessage = "A senha deve ter no mínimo 6 caracteres")]
    [DataType(DataType.Password)]
    [Display(Name = "Senha")]
    public string Senha { get; set; }

    [Required(ErrorMessage = "Confirme a senha")]
    [Compare("Senha", ErrorMessage = "As senhas não coincidem")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirmar Senha")]
    public string ConfirmarSenha { get; set; }
}
