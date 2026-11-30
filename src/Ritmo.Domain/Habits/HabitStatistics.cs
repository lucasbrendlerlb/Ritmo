namespace Ritmo.Domain.Habits;

/// <summary>
/// Sequências, taxa de conclusão e meta semanal. Funções puras: recebem o hábito, os dias cumpridos
/// e "hoje", e não tocam no banco. As regras estão descritas em docs/ideia.md.
/// </summary>
public static class HabitStatistics
{
    // ---------- Sequência atual ----------

    public static int CurrentStreak(Habit habit, IReadOnlySet<DateOnly> done, DateOnly today) =>
        habit.IsWeekly ? CurrentWeeklyStreak(habit, done, today) : CurrentDailyStreak(habit, done, today);

    private static int CurrentDailyStreak(Habit habit, IReadOnlySet<DateOnly> done, DateOnly today)
    {
        var streak = 0;
        for (var day = today; day >= habit.CreatedOn; day = day.AddDays(-1))
        {
            if (!habit.IsScheduledOn(day))
            {
                continue; // dia não previsto: não conta nem quebra
            }

            if (done.Contains(day))
            {
                streak++;
            }
            else if (day != today) // hoje ainda está em aberto e não quebra
            {
                break;
            }
        }

        return streak;
    }

    private static int CurrentWeeklyStreak(Habit habit, IReadOnlySet<DateOnly> done, DateOnly today)
    {
        var currentWeek = RitmoCalendar.StartOfWeek(today);
        var firstWeek = RitmoCalendar.StartOfWeek(habit.CreatedOn);

        var streak = 0;
        for (var week = currentWeek; week >= firstWeek; week = week.AddDays(-7))
        {
            if (CountInWeek(done, week) >= WeeklyTarget(habit, week, habit.CreatedOn))
            {
                streak++;
            }
            else if (week != currentWeek) // a semana atual ainda está em aberto e não quebra
            {
                break;
            }
        }

        return streak;
    }

    // ---------- Maior sequência ----------

    public static int LongestStreak(Habit habit, IReadOnlySet<DateOnly> done, DateOnly today) =>
        habit.IsWeekly ? LongestWeeklyStreak(habit, done, today) : LongestDailyStreak(habit, done, today);

    private static int LongestDailyStreak(Habit habit, IReadOnlySet<DateOnly> done, DateOnly today)
    {
        int best = 0, run = 0;
        for (var day = habit.CreatedOn; day <= today; day = day.AddDays(1))
        {
            if (!habit.IsScheduledOn(day))
            {
                continue;
            }

            if (done.Contains(day))
            {
                run++;
                best = Math.Max(best, run);
            }
            else if (day != today)
            {
                run = 0;
            }
        }

        return best;
    }

    private static int LongestWeeklyStreak(Habit habit, IReadOnlySet<DateOnly> done, DateOnly today)
    {
        var currentWeek = RitmoCalendar.StartOfWeek(today);

        int best = 0, run = 0;
        for (var week = RitmoCalendar.StartOfWeek(habit.CreatedOn); week <= currentWeek; week = week.AddDays(7))
        {
            if (CountInWeek(done, week) >= WeeklyTarget(habit, week, habit.CreatedOn))
            {
                run++;
                best = Math.Max(best, run);
            }
            else if (week != currentWeek)
            {
                run = 0;
            }
        }

        return best;
    }

    // ---------- Taxa de conclusão ----------

    /// <summary>
    /// Fração (0 a 1) do previsto que foi cumprido nos últimos <paramref name="days"/> dias, contando só a partir
    /// da criação do hábito. O dia de hoje (ou a semana atual) só entra no que já foi feito, para não "punir"
    /// um período ainda em aberto. Devolve null quando ainda não há nada previsto no período.
    /// </summary>
    public static double? CompletionRate(Habit habit, IReadOnlySet<DateOnly> done, DateOnly today, int days)
    {
        var periodStart = RitmoCalendar.Max(habit.CreatedOn, today.AddDays(-(days - 1)));
        if (periodStart > today)
        {
            return null;
        }

        var (completed, expected) = habit.IsWeekly
            ? WeeklyCompletion(habit, done, today, periodStart)
            : DailyCompletion(habit, done, today, periodStart);

        return expected == 0 ? null : (double)completed / expected;
    }

    private static (int Completed, int Expected) DailyCompletion(
        Habit habit, IReadOnlySet<DateOnly> done, DateOnly today, DateOnly periodStart)
    {
        int completed = 0, expected = 0;
        for (var day = periodStart; day <= today; day = day.AddDays(1))
        {
            if (!habit.IsScheduledOn(day))
            {
                continue;
            }

            if (done.Contains(day))
            {
                completed++;
                expected++;
            }
            else if (day != today)
            {
                expected++;
            }
        }

        return (completed, expected);
    }

    private static (int Completed, int Expected) WeeklyCompletion(
        Habit habit, IReadOnlySet<DateOnly> done, DateOnly today, DateOnly periodStart)
    {
        var currentWeek = RitmoCalendar.StartOfWeek(today);

        int completed = 0, expected = 0;
        for (var week = RitmoCalendar.StartOfWeek(periodStart); week <= currentWeek; week = week.AddDays(7))
        {
            var target = WeeklyTarget(habit, week, periodStart);
            var doneInWeek = Enumerable.Range(0, 7)
                .Select(i => week.AddDays(i))
                .Count(day => day >= periodStart && day <= today && done.Contains(day));
            var achieved = Math.Min(doneInWeek, target);

            completed += achieved;
            expected += week == currentWeek ? achieved : target;
        }

        return (completed, expected);
    }

    // ---------- Meta semanal ----------

    /// <summary>
    /// Meta de uma semana. Se a semana começa antes de <paramref name="from"/> (por exemplo, a semana em que o hábito
    /// foi criado), a meta é limitada aos dias que sobraram: quem cria "3 vezes por semana" num sábado tem meta 2.
    /// </summary>
    public static int WeeklyTarget(Habit habit, DateOnly weekStart, DateOnly from)
    {
        var firstDay = RitmoCalendar.Max(weekStart, from);
        var daysAvailable = weekStart.AddDays(6).DayNumber - firstDay.DayNumber + 1;
        return Math.Clamp(Math.Min(habit.TimesPerWeek ?? 0, daysAvailable), 0, 7);
    }

    /// <summary>Quantos dias cumpridos há na semana que começa em <paramref name="weekStart"/>.</summary>
    public static int CountInWeek(IReadOnlySet<DateOnly> done, DateOnly weekStart) =>
        Enumerable.Range(0, 7).Count(i => done.Contains(weekStart.AddDays(i)));
}
