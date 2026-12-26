namespace Emprestimos.Domain.Comum;

/// <summary>Erro de regra de negócio, com código estável para a camada de aplicação.</summary>
public sealed record ErroDominio(string Codigo, string Mensagem);

/// <summary>
/// Lançada quando uma invariante do domínio é violada. A camada de aplicação
/// converte em resultado de falha; nunca chega crua ao usuário.
/// </summary>
public sealed class DominioException(ErroDominio erro) : Exception(erro.Mensagem)
{
    public ErroDominio Erro { get; } = erro;
}

public static class ErrosDominio
{
    public static DominioException CampoObrigatorio(string campo) =>
        new(new ErroDominio("campo_obrigatorio", $"O campo {campo} é obrigatório."));

    public static DominioException CampoMuitoLongo(string campo, int maximo) =>
        new(new ErroDominio("campo_muito_longo", $"O campo {campo} deve ter no máximo {maximo} caracteres."));

    public static DominioException IsbnInvalido() =>
        new(new ErroDominio("isbn_invalido", "Informe um ISBN-10 ou ISBN-13 válido."));

    public static DominioException AnoPublicacaoInvalido(int anoAtual) =>
        new(new ErroDominio("ano_publicacao_invalido", $"O ano de publicação deve estar entre 1500 e {anoAtual}."));

    public static DominioException QuantidadeInvalida() =>
        new(new ErroDominio("quantidade_invalida", "A quantidade de exemplares deve ser maior que zero."));

    public static DominioException QuantidadeAbaixoDosEmprestados(int emprestados) =>
        new(new ErroDominio("quantidade_abaixo_dos_emprestados",
            $"A quantidade total não pode ser menor que os {emprestados} exemplar(es) emprestado(s) no momento."));

    public static DominioException SemExemplaresDisponiveis() =>
        new(new ErroDominio("sem_exemplares_disponiveis", "Não há exemplares disponíveis para empréstimo."));

    public static DominioException TodosExemplaresDisponiveis() =>
        new(new ErroDominio("todos_exemplares_disponiveis",
            "Todos os exemplares já estão disponíveis; não há devolução a registrar."));

    public static DominioException LivroExcluido() =>
        new(new ErroDominio("livro_excluido", "Este livro foi excluído do catálogo."));

    public static DominioException LivroComEmprestimoAtivo() =>
        new(new ErroDominio("livro_com_emprestimo_ativo",
            "Não é possível excluir um livro com empréstimo ativo."));

    public static DominioException EmprestimoJaDevolvido() =>
        new(new ErroDominio("emprestimo_ja_devolvido", "Este empréstimo já foi devolvido."));

    public static DominioException RenovacaoNaoPermitida(string motivo) =>
        new(new ErroDominio("renovacao_nao_permitida", motivo));

    public static DominioException LivroDivergente() =>
        new(new ErroDominio("livro_divergente", "O livro informado não corresponde ao empréstimo."));
}
