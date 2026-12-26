namespace Emprestimos.Web.Models;

/// <summary>
/// Datas são gravadas em UTC; a exibição converte para o fuso do Brasil
/// para o dia mostrado não deslocar conforme o servidor.
/// </summary>
public static class FormatoData
{
    private static readonly TimeZoneInfo FusoBrasil =
        TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public static string Dia(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.SpecifyKind(utc, DateTimeKind.Utc), FusoBrasil)
            .ToString("dd/MM/yyyy");

    public static string Dia(DateTime? utc) => utc is null ? "—" : Dia(utc.Value);
}
