using Microsoft.EntityFrameworkCore.ChangeTracking.Internal;
using System.Linq.Expressions;

namespace EmprestimosApp.Models
{
    public class LivroModel
    {
        public Guid Id { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; }
        public bool IsDeleted { get; set; }
        public string Title { get; private set; } = null!;
        public string ISBN { get; private set; } = null!;
        public int PublishYear { get; private set; }
        public int TotalQuantity { get; private set; }
        public int AvailableQuantity { get; private set; }

        public ICollection<EmprestimosModel> Emprestimos { get; set; } = new List<EmprestimosModel>();

        public LivroModel()
        {
            
        }

        public LivroModel(string title, string isbn, int publishYear, int totalQuantity)
        {
            Id = Guid.NewGuid();
            SetTitle(title);
            SetISBN(isbn);
            SetPublishYear(publishYear);
            SetTotalQuantity(totalQuantity); 
        }

        public void SetTitle(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Título é obrigatório");
            Title = title;
        }

        public void SetISBN(string isbn)
        {
            if (string.IsNullOrWhiteSpace(isbn))
                throw new ArgumentException("ISBN é obrigatório");

            ISBN = isbn;
        }

        public void SetPublishYear(int publishYear)
        {
            if (publishYear < 1900 || publishYear > DateTime.Now.Year)
                throw new ArgumentException("Ano de publicação inválido");
        }

        public void SetTotalQuantity(int totalQuantity)
        {
            if (totalQuantity <= 0)
                throw new ArgumentException("Quantidade deve ser maior que zero");
            Console.WriteLine(totalQuantity);
           TotalQuantity = totalQuantity;
           AvailableQuantity = totalQuantity;
        }

        public void LendBook()
        {
            if (AvailableQuantity <= 0)
                throw new InvalidOperationException("Não há examplares disponíveis.");
            AvailableQuantity--;                
        }

        public void ReturnBook()
        {
            if (AvailableQuantity >= TotalQuantity)
                throw new InvalidOperationException("Todos os examplares estão disponíveis");
            AvailableQuantity++;
        }

    
        
    }
}
