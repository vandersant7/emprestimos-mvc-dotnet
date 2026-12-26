namespace Emprestimos.Domain.Comum;

internal static class Validacao
{
    public static string TextoObrigatorio(string? valor, string campo, int tamanhoMaximo)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw ErrosDominio.CampoObrigatorio(campo);
        }

        string texto = valor.Trim();
        if (texto.Length > tamanhoMaximo)
        {
            throw ErrosDominio.CampoMuitoLongo(campo, tamanhoMaximo);
        }

        return texto;
    }

    /// <summary>O domínio trabalha sempre em UTC; a conversão para exibição é da interface.</summary>
    public static DateTime GarantirUtc(DateTime dataHora, string parametro)
    {
        if (dataHora.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("A data/hora deve estar em UTC.", parametro);
        }

        return dataHora;
    }
}
