using System.ComponentModel.DataAnnotations;
using Ritmo.Domain.Habits;

namespace Ritmo.Api.Habits;

/// <summary>Dados para criar ou editar um hábito.</summary>
public record HabitRequest(
    [Required(ErrorMessage = "Informe o nome.")]
    [MaxLength(Habit.NameMaxLength, ErrorMessage = "O nome pode ter no máximo 80 caracteres.")]
    string Name,

    [MaxLength(Habit.DescriptionMaxLength, ErrorMessage = "A descrição pode ter no máximo 500 caracteres.")]
    string? Description,

    [Required(ErrorMessage = "Escolha uma cor.")]
    HabitColor? Color,

    [Required(ErrorMessage = "Escolha a frequência.")]
    FrequencyType? FrequencyType,

    /// <summary>Dias previstos, quando a frequência é "dias da semana".</summary>
    IReadOnlyList<DayOfWeek>? WeekDays,

    /// <summary>Meta semanal, quando a frequência é "X vezes por semana".</summary>
    int? TimesPerWeek) : IValidatableObject
{
    public const int MaxTimesPerWeek = 6; // 7 vezes por semana é o mesmo que diária

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FrequencyType == Domain.Habits.FrequencyType.WeekDays && (WeekDays is null || WeekDays.Count == 0))
        {
            yield return new ValidationResult("Escolha pelo menos um dia da semana.", [nameof(WeekDays)]);
        }

        if (FrequencyType == Domain.Habits.FrequencyType.TimesPerWeek
            && (TimesPerWeek is null || TimesPerWeek < 1 || TimesPerWeek > MaxTimesPerWeek))
        {
            yield return new ValidationResult(
                $"A meta semanal deve ser de 1 a {MaxTimesPerWeek} vezes. Para todos os dias, use a frequência diária.",
                [nameof(TimesPerWeek)]);
        }
    }

    /// <summary>Copia os dados para a entidade, guardando só o campo que vale para a frequência escolhida.</summary>
    public void ApplyTo(Habit habit)
    {
        habit.Name = Name.Trim();
        habit.Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();
        habit.Color = Color!.Value;
        habit.FrequencyType = FrequencyType!.Value;
        habit.WeekDays = habit.FrequencyType == Domain.Habits.FrequencyType.WeekDays
            ? WeekDays!.Aggregate(Domain.Habits.WeekDays.None, (all, day) => all | Habit.ToWeekDays(day))
            : Domain.Habits.WeekDays.None;
        habit.TimesPerWeek = habit.FrequencyType == Domain.Habits.FrequencyType.TimesPerWeek ? TimesPerWeek : null;
    }
}

/// <summary>Hábito na lista "Meus hábitos".</summary>
public record HabitResponse(
    int Id,
    string Name,
    string? Description,
    HabitColor Color,
    FrequencyType FrequencyType,
    IReadOnlyList<DayOfWeek> WeekDays,
    int? TimesPerWeek,
    bool IsArchived,
    DateOnly CreatedOn,
    int CurrentStreak)
{
    // Ordem da semana brasileira: segunda a domingo.
    private static readonly DayOfWeek[] WeekOrder =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
    ];

    public static HabitResponse From(Habit habit, int currentStreak) => new(
        habit.Id,
        habit.Name,
        habit.Description,
        habit.Color,
        habit.FrequencyType,
        WeekOrder.Where(day => habit.WeekDays.HasFlag(Habit.ToWeekDays(day))).ToList(),
        habit.TimesPerWeek,
        habit.IsArchived,
        habit.CreatedOn,
        currentStreak);
}

/// <summary>
/// Tela do hábito: dados, estatísticas e os dias cumpridos nos últimos 12 meses (para o heatmap).
/// <paramref name="Today"/> é o dia em Brasília, para o frontend não depender do relógio do navegador.
/// </summary>
public record HabitDetailsResponse(
    DateOnly Today,
    HabitResponse Habit,
    int LongestStreak,
    double? CompletionRate30,
    double? CompletionRate90,
    IReadOnlyList<DateOnly> CheckIns);

/// <summary>Hábitos previstos para um dia (tela "Hoje" e registro de dias anteriores).</summary>
public record AgendaResponse(DateOnly Date, DateOnly Today, IReadOnlyList<AgendaItem> Habits);

public record AgendaItem(
    int Id,
    string Name,
    HabitColor Color,
    FrequencyType FrequencyType,
    bool Done,
    WeekProgress? WeekProgress);

/// <summary>Progresso da semana para hábitos "X vezes por semana" (ex.: 2 de 3).</summary>
public record WeekProgress(int Done, int Target);
