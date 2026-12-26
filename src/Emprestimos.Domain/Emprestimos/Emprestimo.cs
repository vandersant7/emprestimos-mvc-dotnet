using Emprestimos.Domain.Comum;
using Emprestimos.Domain.Livros;

namespace Emprestimos.Domain.Emprestimos;

/// <summary>
/// Empréstimo de um exemplar a um leitor. "Atrasado" é calculado a partir
/// do prazo, nunca gravado, para não dessincronizar com o passar do tempo.
/// </summary>
public sealed class Emprestimo
{
    // Construtor para o EF Core materializar a entidade.
    private Emprestimo()
    {
        LeitorId = string.Empty;
    }

    private Emprestimo(Guid livroId, string leitorId, DateTime agora)
    {
        Id = Guid.NewGuid();
        LivroId = livroId;
        LeitorId = leitorId;
        DataEmprestimo = agora;
        DataPrevistaDevolucao = agora.AddDays(RegrasEmprestimo.PrazoDias);
        Status = StatusEmprestimo.Ativo;
    }

    public Guid Id { get; private set; }
    public Guid LivroId { get; private set; }

    /// <summary>Identificador do usuário (Identity). A chave estrangeira entra com o Identity.</summary>
    public string LeitorId { get; private set; }

    public DateTime DataEmprestimo { get; private set; }
    public DateTime DataPrevistaDevolucao { get; private set; }
    public DateTime? DataDevolucao { get; private set; }
    public int RenovacoesUtilizadas { get; private set; }
    public StatusEmprestimo Status { get; private set; }

    public bool EstaAtivo => Status == StatusEmprestimo.Ativo;

    public bool EstaAtrasado(DateTime agora) =>
        EstaAtivo && Validacao.GarantirUtc(agora, nameof(agora)) > DataPrevistaDevolucao;

    public int DiasDeAtraso(DateTime agora) =>
        EstaAtrasado(agora) ? (int)Math.Ceiling((agora - DataPrevistaDevolucao).TotalDays) : 0;

    /// <summary>
    /// Cria o empréstimo e dá baixa no exemplar. Limite de ativos e bloqueio
    /// por atraso dependem de consulta e são verificados na aplicação,
    /// usando <see cref="RegrasEmprestimo"/> e <see cref="EstaAtrasado"/>.
    /// </summary>
    public static Emprestimo Criar(Livro livro, string leitorId, DateTime agora)
    {
        ArgumentNullException.ThrowIfNull(livro);
        Validacao.GarantirUtc(agora, nameof(agora));
        string leitor = Validacao.TextoObrigatorio(leitorId, "leitor", 450);

        livro.RegistrarEmprestimo(agora);
        return new Emprestimo(livro.Id, leitor, agora);
    }

    public void Renovar(DateTime agora)
    {
        Validacao.GarantirUtc(agora, nameof(agora));
        if (!EstaAtivo)
        {
            throw ErrosDominio.EmprestimoJaDevolvido();
        }

        if (EstaAtrasado(agora))
        {
            throw ErrosDominio.RenovacaoNaoPermitida(
                "Não é possível renovar um empréstimo atrasado. Devolva o livro para regularizar.");
        }

        if (RenovacoesUtilizadas >= RegrasEmprestimo.MaximoRenovacoes)
        {
            throw ErrosDominio.RenovacaoNaoPermitida(
                "Este empréstimo já utilizou a renovação permitida.");
        }

        DataPrevistaDevolucao = DataPrevistaDevolucao.AddDays(RegrasEmprestimo.PrazoDias);
        RenovacoesUtilizadas++;
    }

    public void Devolver(Livro livro, DateTime agora)
    {
        ArgumentNullException.ThrowIfNull(livro);
        Validacao.GarantirUtc(agora, nameof(agora));
        if (!EstaAtivo)
        {
            throw ErrosDominio.EmprestimoJaDevolvido();
        }

        if (livro.Id != LivroId)
        {
            throw ErrosDominio.LivroDivergente();
        }

        livro.RegistrarDevolucao(agora);
        Status = StatusEmprestimo.Devolvido;
        DataDevolucao = agora;
    }
}
