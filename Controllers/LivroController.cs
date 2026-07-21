using EmprestimosApp.Data;
using EmprestimosApp.Models;
using EmprestimosApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmprestimosApp.Controllers
{
    public class LivroController(AppDbContext context) : Controller
    {
        private readonly AppDbContext _context = context;
        public async Task<IActionResult> Index()
        {
            var livros = await _context.Livros
                .Where(l => !l.IsDeleted)
                .OrderBy(l => l.Title)
                .AsNoTracking()
                .ToListAsync();

            return View(livros);
        }

        public async Task<IActionResult> Details(Guid? id)
        {
            if (id is not null)
            {
                var livroId = await _context.Livros
                .Include(l => l.Emprestimos)
                .FirstOrDefaultAsync(m => m.Id == id);

                return View(livroId);
            }

            return NotFound(id);
        }

        public IActionResult Create()
        {
            return View(new LivroCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LivroCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var livro = new LivroModel();

            livro.SetTitle(model.Title);
            livro.SetISBN(model.ISBN);
            livro.SetPublishYear(model.PublishYear);
            livro.SetTotalQuantity(model.TotalQuantity);

            livro.CreatedAt = DateTime.Now;
            livro.UpdatedAt = DateTime.Now;
            livro.IsDeleted = false;

            await _context.Livros.AddAsync(livro);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(Guid? id)
        {
            if (id == null) return NotFound();

            var livro = await _context.Livros.FindAsync(id);

            if (livro == null) return NotFound();

            var viewModel = new LivroEditViewModel()
            {

                Id = livro.Id,
                Title = livro.Title,
                ISBN = livro.ISBN,
                PublishYear = livro.PublishYear,
                TotalQuantity = livro.TotalQuantity,

            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, LivroEditViewModel model)
        {
            if (id != model.Id) return NotFound();

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var livro = await _context.Livros.FindAsync(id);

            if (livro == null) return NotFound();

            livro.SetTitle(model.Title);
            livro.SetISBN(model.ISBN);
            livro.SetPublishYear(model.PublishYear);
            livro.SetTotalQuantity(model.TotalQuantity);

            livro.UpdatedAt = DateTime.UtcNow;

            try
            {
                _context.Update(livro);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!LivroExists(id))
                {
                    return NotFound();
                    throw;
                }

            }
            return RedirectToAction(nameof(Index));

        }

        public async Task<IActionResult> Delete(Guid? id)
        {
            if (id == null) return NotFound();

            var livro = _context.Livros.FirstOrDefaultAsync(m => m.Id == id);

            if (livro == null) return NotFound();

            return View();
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid? id)
        {
            var livro = await _context.Livros.FindAsync(id);
            if (livro is not null)
            {
                livro.IsDeleted = true;
                livro.UpdatedAt = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private bool LivroExists(Guid id)
        {
            return _context.Livros.Any(l => l.Id == id);
        }
    }
}
