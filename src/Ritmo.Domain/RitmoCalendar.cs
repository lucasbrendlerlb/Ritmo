namespace Ritmo.Domain;

/// <summary>
/// Datas do app. "Hoje" é sempre o dia em Brasília, qualquer que seja o fuso do servidor
/// (no Azure, o servidor roda em UTC: às 22h de Brasília, lá já é o dia seguinte).
/// </summary>
public static class RitmoCalendar
{
    /// <summary>Quantos dias para trás um check-in pode ser registrado.</summary>
    public const int BackfillDays = 7;

    // "America/Sao_Paulo" é o identificador IANA; o .NET o aceita no Linux e também no Windows.
    public static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public static DateOnly Today(TimeProvider clock) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZone).DateTime);

    /// <summary>Segunda-feira da semana da data (as semanas vão de segunda a domingo).</summary>
    public static DateOnly StartOfWeek(DateOnly date) =>
        date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    public static DateOnly Max(DateOnly a, DateOnly b) => a > b ? a : b;

    /// <summary>Se dá para registrar check-ins nesse dia: hoje e até 7 dias atrás. Devolve a mensagem de erro, ou null.</summary>
    public static string? ValidateRecordableDay(DateOnly date, DateOnly today)
    {
        if (date > today)
        {
            return "Não é possível registrar datas futuras.";
        }

        if (date < today.AddDays(-BackfillDays))
        {
            return $"Só é possível registrar até {BackfillDays} dias atrás.";
        }

        return null;
    }
}
