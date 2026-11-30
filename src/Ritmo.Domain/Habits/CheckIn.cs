namespace Ritmo.Domain.Habits;

/// <summary>Registro de que um hábito foi cumprido em um dia. No máximo um por hábito por dia.</summary>
public class CheckIn
{
    public int Id { get; set; }

    public int HabitId { get; set; }
    public Habit Habit { get; set; } = null!;

    /// <summary>Dia do cumprimento, sem hora.</summary>
    public DateOnly Date { get; set; }
}
