using EmprestimosApp.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmprestimosApp.Controllers
{
    public class EmprestimoController(AppDbContext appDbContext) : Controller
    {
        private readonly AppDbContext _appDbContext = appDbContext;
        public async Task<IActionResult> Index()
        {
            var emprestimos = await _appDbContext.Emprestimos.ToListAsync();

            return View(emprestimos);
        }
    }
}
