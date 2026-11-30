namespace Ritmo.Domain.Habits;

public enum FrequencyType
{
    /// <summary>Previsto todos os dias.</summary>
    Daily,

    /// <summary>Previsto em dias específicos da semana.</summary>
    WeekDays,

    /// <summary>Meta de X vezes por semana, sem dias fixos.</summary>
    TimesPerWeek,
}
