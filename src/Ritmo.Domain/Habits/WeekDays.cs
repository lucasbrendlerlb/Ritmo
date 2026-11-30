namespace Ritmo.Domain.Habits;

/// <summary>
/// Conjunto de dias da semana. Cada dia é um bit, então "seg, qua e sex" cabe num único número
/// (Monday | Wednesday | Friday = 1 + 4 + 16 = 21).
/// </summary>
[Flags]
public enum WeekDays
{
    None = 0,
    Monday = 1,
    Tuesday = 2,
    Wednesday = 4,
    Thursday = 8,
    Friday = 16,
    Saturday = 32,
    Sunday = 64,
}
