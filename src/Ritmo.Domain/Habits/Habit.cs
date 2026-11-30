namespace Ritmo.Domain.Habits;

public class Habit
{
    public const int NameMaxLength = 80;
    public const int DescriptionMaxLength = 500;

    public int Id { get; set; }

    /// <summary>Dono do hábito (Id do usuário do Identity).</summary>
    public string UserId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public HabitColor Color { get; set; }

    public FrequencyType FrequencyType { get; set; }

    /// <summary>Dias previstos. Usado só quando <see cref="FrequencyType"/> é <see cref="FrequencyType.WeekDays"/>.</summary>
    public WeekDays WeekDays { get; set; }

    /// <summary>Meta semanal. Usado só quando <see cref="FrequencyType"/> é <see cref="FrequencyType.TimesPerWeek"/>.</summary>
    public int? TimesPerWeek { get; set; }

    public bool IsArchived { get; set; }

    /// <summary>Data de criação no fuso de Brasília; marca o início do período das estatísticas.</summary>
    public DateOnly CreatedOn { get; set; }

    public List<CheckIn> CheckIns { get; set; } = [];

    /// <summary>Diária e dias da semana são medidas por dia; "X vezes por semana", por semana.</summary>
    public bool IsWeekly => FrequencyType == FrequencyType.TimesPerWeek;

    /// <summary>Se o dia é previsto. Para hábitos semanais, qualquer dia conta para a meta.</summary>
    public bool IsScheduledOn(DateOnly date) => FrequencyType switch
    {
        FrequencyType.Daily => true,
        FrequencyType.WeekDays => WeekDays.HasFlag(ToWeekDays(date.DayOfWeek)),
        FrequencyType.TimesPerWeek => true,
        _ => false,
    };

    /// <summary>Se o hábito aceita marcar ou desmarcar esse dia. Devolve a mensagem de erro, ou null.</summary>
    public string? ValidateCheckInDay(DateOnly date, DateOnly today)
    {
        if (IsArchived)
        {
            return "Este hábito está arquivado. Reative-o para registrar.";
        }

        if (RitmoCalendar.ValidateRecordableDay(date, today) is { } error)
        {
            return error;
        }

        if (date < CreatedOn)
        {
            return "O hábito ainda não existia nessa data.";
        }

        return null;
    }

    public static WeekDays ToWeekDays(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => WeekDays.Monday,
        DayOfWeek.Tuesday => WeekDays.Tuesday,
        DayOfWeek.Wednesday => WeekDays.Wednesday,
        DayOfWeek.Thursday => WeekDays.Thursday,
        DayOfWeek.Friday => WeekDays.Friday,
        DayOfWeek.Saturday => WeekDays.Saturday,
        DayOfWeek.Sunday => WeekDays.Sunday,
        _ => WeekDays.None,
    };
}
