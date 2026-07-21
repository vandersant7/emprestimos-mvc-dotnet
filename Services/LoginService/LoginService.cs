using EmprestimosApp.Data;
using EmprestimosApp.Models;
using EmprestimosApp.Models.DTOs;
using EmprestimosApp.Services.SenhaService;

namespace EmprestimosApp.Services.LoginService
{
    public class LoginService : ILoginService
    {
        private readonly AppDbContext _context;
        private readonly ISenhaService _senhaService;
        public LoginService(AppDbContext context, ISenhaService senhaService)
        {
            _context = context;
            _senhaService = senhaService;
        }
        public async Task<ResponseModel<UsuarioModel>> RegistrarUsuario(UsuarioRegistroDTO dto)
        {
            ResponseModel<UsuarioModel> response = new();
            try
            {
                if(VerificarSeEmailExiste(dto))
                {
                    response.Mensagem = "Email/Usuário já cadastrado";
                    response.Status = false;

                    return response;
                }


                _senhaService.CriarSenhaHash(dto.Senha, out byte[] senhaHash, out byte[] senhaSalt);

                var usuario = new UsuarioModel
                {
                    Nome = dto.Nome,
                    Sobrenome = dto.Sobrenome,
                    Email = dto.Email,
                    SenhaHash = senhaHash,
                    SenhaSalt = senhaSalt

                };

                _context.Add(usuario);
                await _context.SaveChangesAsync();

                response.Mensagem = "Usuário criado sucesso";

                return response;

            }
            catch (Exception ex)
            {
                response.Mensagem = ex.Message;
                response.Status = false;

                return response;
            }
        }

        private bool VerificarSeEmailExiste(UsuarioRegistroDTO dto)
        {
            var usuario = _context.Usuarios.FirstOrDefault(u => u.Email == dto.Email);

            if (usuario is null) return false;

            return true;
        }
    }
}
