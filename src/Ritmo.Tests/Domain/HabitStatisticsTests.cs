using Ritmo.Domain;
using Ritmo.Domain.Habits;

namespace Ritmo.Tests.Domain;

public class HabitStatisticsTests
{
    // Novembro de 2026: dia 2 é segunda-feira; semanas: 2–8, 9–15, 16–22, 23–29.
    private static DateOnly Nov(int day) => new(2026, 11, day);

    private static Habit Daily(DateOnly createdOn) =>
        new() { FrequencyType = FrequencyType.Daily, CreatedOn = createdOn };

    private static Habit OnDays(DateOnly createdOn, WeekDays days) =>
        new() { FrequencyType = FrequencyType.WeekDays, WeekDays = days, CreatedOn = createdOn };

    private static Habit Weekly(DateOnly createdOn, int times) =>
        new() { FrequencyType = FrequencyType.TimesPerWeek, TimesPerWeek = times, CreatedOn = createdOn };

    private static HashSet<DateOnly> Done(params int[] days) => days.Select(Nov).ToHashSet();

    [Fact]
    public void Calendar_week_starts_on_monday()
    {
        Assert.Equal(DayOfWeek.Monday, Nov(2).DayOfWeek);
        Assert.Equal(Nov(23), RitmoCalendar.StartOfWeek(Nov(29))); // domingo → segunda anterior
        Assert.Equal(Nov(23), RitmoCalendar.StartOfWeek(Nov(23)));
    }

    // ---------- Diária ----------

    [Fact]
    public void Daily_today_still_open_does_not_break_the_streak()
    {
        var habit = Daily(Nov(1));

        var streak = HabitStatistics.CurrentStreak(habit, Done(22, 23, 24), today: Nov(25));

        Assert.Equal(3, streak);
    }

    [Fact]
    public void Daily_today_done_counts()
    {
        var habit = Daily(Nov(1));

        Assert.Equal(4, HabitStatistics.CurrentStreak(habit, Done(22, 23, 24, 25), today: Nov(25)));
    }

    [Fact]
    public void Daily_missed_yesterday_breaks_the_streak()
    {
        var habit = Daily(Nov(1));

        Assert.Equal(0, HabitStatistics.CurrentStreak(habit, Done(20, 21, 22, 23), today: Nov(25)));
        Assert.Equal(1, HabitStatistics.CurrentStreak(habit, Done(20, 21, 22, 23, 25), today: Nov(25)));
    }

    [Fact]
    public void Daily_longest_streak()
    {
        var habit = Daily(Nov(1));

        var longest = HabitStatistics.LongestStreak(habit, Done(3, 4, 5, 6, 7, 10, 11, 24), today: Nov(25));

        Assert.Equal(5, longest);
    }

    // ---------- Dias da semana ----------

    [Fact]
    public void Week_days_unscheduled_days_do_not_break_the_streak()
    {
        // seg, qua e sex; hoje é quinta-feira (não prevista)
        var habit = OnDays(Nov(1), WeekDays.Monday | WeekDays.Wednesday | WeekDays.Friday);
        Assert.Equal(DayOfWeek.Thursday, Nov(26).DayOfWeek);

        // sex 20, seg 23 e qua 25 cumpridos; qua 18 não
        var streak = HabitStatistics.CurrentStreak(habit, Done(16, 20, 23, 25), today: Nov(26));

        Assert.Equal(3, streak);
    }

    // ---------- X vezes por semana ----------

    [Fact]
    public void Weekly_counts_consecutive_weeks_with_the_goal_met()
    {
        var habit = Weekly(Nov(2), times: 3);
        var done = Done(2, 4, 6, /* */ 9, 10, 11, /* */ 16, 18, 20, /* semana atual: */ 24);

        Assert.Equal(3, HabitStatistics.CurrentStreak(habit, done, today: Nov(25)));
        Assert.Equal(3, HabitStatistics.LongestStreak(habit, done, today: Nov(25)));
    }

    [Fact]
    public void Weekly_missed_goal_breaks_the_streak()
    {
        var habit = Weekly(Nov(2), times: 3);
        var done = Done(2, 4, 6, /* só 2: */ 9, 10, /* */ 16, 18, 20);

        Assert.Equal(1, HabitStatistics.CurrentStreak(habit, done, today: Nov(25)));
    }

    [Fact]
    public void Weekly_first_week_goal_is_limited_to_the_days_left()
    {
        // criado num sábado com meta 3: na primeira semana só sobram sábado e domingo
        var habit = Weekly(Nov(21), times: 3);
        Assert.Equal(DayOfWeek.Saturday, Nov(21).DayOfWeek);

        Assert.Equal(2, HabitStatistics.WeeklyTarget(habit, Nov(16), from: Nov(21)));
        Assert.Equal(1, HabitStatistics.CurrentStreak(habit, Done(21, 22, 24), today: Nov(25)));
    }

    // ---------- Taxa de conclusão ----------

    [Fact]
    public void Completion_rate_ignores_today_while_it_is_open()
    {
        var habit = Daily(Nov(16));
        var done = Done(16, 17, 18, 20, 22, 24); // 6 de 9 dias passados (16 a 24)

        Assert.Equal(6.0 / 9, HabitStatistics.CompletionRate(habit, done, today: Nov(25), days: 30));

        done.Add(Nov(25)); // hoje feito: entra nas duas contas
        Assert.Equal(7.0 / 10, HabitStatistics.CompletionRate(habit, done, today: Nov(25), days: 30));
    }

    [Fact]
    public void Completion_rate_is_null_when_nothing_was_expected_yet()
    {
        var habit = Daily(Nov(25));

        Assert.Null(HabitStatistics.CompletionRate(habit, Done(), today: Nov(25), days: 30));
    }

    [Fact]
    public void Completion_rate_uses_only_the_requested_window()
    {
        var habit = Daily(Nov(1));
        var done = Done(1, 2, 3, 4, 5, /* últimos 7 dias: */ 19, 20, 21, 22, 23, 24, 25);

        // janela de 7 dias: 19 a 25, tudo cumprido
        Assert.Equal(1.0, HabitStatistics.CompletionRate(habit, done, today: Nov(25), days: 7));
    }

    [Fact]
    public void Weekly_completion_rate_caps_each_week_at_the_goal()
    {
        var habit = Weekly(Nov(2), times: 3);
        // 3 de 3, 2 de 3, 4 (conta 3) de 3, semana atual com 1 (em aberto: conta só o feito)
        var done = Done(2, 4, 6, /* */ 9, 10, /* */ 16, 17, 18, 20, /* */ 24);

        Assert.Equal(9.0 / 10, HabitStatistics.CompletionRate(habit, done, today: Nov(25), days: 30));
    }
}
