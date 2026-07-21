using EmprestimosApp.Models;
using EmprestimosApp.Models.DTOs;

namespace EmprestimosApp.Services.LoginService
{
    public interface ILoginService
    {
        Task<ResponseModel<UsuarioModel>> RegistrarUsuario(UsuarioRegistroDTO dto);
    }
}
