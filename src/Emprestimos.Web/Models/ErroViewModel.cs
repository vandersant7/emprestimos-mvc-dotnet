namespace Emprestimos.Web.Models;

public sealed class ErroViewModel
{
    public string? RequestId { get; set; }

    public bool MostrarRequestId => !string.IsNullOrEmpty(RequestId);
}
