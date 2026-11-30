using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ritmo.Domain;
using Ritmo.Infrastructure.Data;
using Ritmo.Tests.Infrastructure;

namespace Ritmo.Tests.Habits;

public class HabitsTests(RitmoApiFactory factory) : IClassFixture<RitmoApiFactory>
{
    private static DateOnly Today => RitmoCalendar.Today(TimeProvider.System);

    [Fact]
    public async Task Create_then_list()
    {
        var client = await LoggedInClientAsync();

        var create = await client.PostAsJsonAsync("/api/habits", new { name = "  Ler 10 páginas ", color = "green", frequencyType = "daily" });

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.NotNull(create.Headers.Location);

        var list = await client.GetFromJsonAsync<HabitDto[]>("/api/habits");
        var habit = Assert.Single(list!);
        Assert.Equal("Ler 10 páginas", habit.Name);
        Assert.Equal("daily", habit.FrequencyType);
        Assert.Equal(0, habit.CurrentStreak);
    }

    [Fact]
    public async Task Week_days_frequency_requires_at_least_one_day()
    {
        var client = await LoggedInClientAsync();

        var response = await client.PostAsJsonAsync("/api/habits",
            new { name = "Academia", color = "blue", frequencyType = "weekDays", weekDays = Array.Empty<string>() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Escolha pelo menos um dia da semana.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Week_days_are_returned_in_order()
    {
        var client = await LoggedInClientAsync();

        var response = await client.PostAsJsonAsync("/api/habits",
            new { name = "Academia", color = "blue", frequencyType = "weekDays", weekDays = new[] { "friday", "monday", "wednesday" } });

        var habit = await response.Content.ReadFromJsonAsync<HabitDto>();
        Assert.Equal(["monday", "wednesday", "friday"], habit!.WeekDays);
    }

    [Fact]
    public async Task Habits_of_another_user_are_not_found()
    {
        var owner = await LoggedInClientAsync();
        var habitId = await CreateDailyHabitAsync(owner);
        var stranger = await LoggedInClientAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/habits/{habitId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PutAsync(CheckInUrl(habitId, Today), null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync($"/api/habits/{habitId}/archive", null)).StatusCode);
        Assert.Empty((await stranger.GetFromJsonAsync<HabitDto[]>("/api/habits"))!);
    }

    [Fact]
    public async Task Requests_without_login_return_401()
    {
        var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/habits")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/agenda")).StatusCode);
    }

    [Fact]
    public async Task Check_in_today_is_idempotent_and_shows_up_everywhere()
    {
        var client = await LoggedInClientAsync();
        var habitId = await CreateDailyHabitAsync(client);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync(CheckInUrl(habitId, Today), null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync(CheckInUrl(habitId, Today), null)).StatusCode);

        var agenda = await client.GetFromJsonAsync<AgendaDto>("/api/agenda");
        Assert.True(Assert.Single(agenda!.Habits).Done);

        var details = await client.GetFromJsonAsync<HabitDetailsDto>($"/api/habits/{habitId}");
        Assert.Equal(1, details!.Habit.CurrentStreak);
        Assert.Equal([Today], details.CheckIns);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(CheckInUrl(habitId, Today))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(CheckInUrl(habitId, Today))).StatusCode);

        agenda = await client.GetFromJsonAsync<AgendaDto>("/api/agenda");
        Assert.False(Assert.Single(agenda!.Habits).Done);
    }

    [Fact]
    public async Task Check_in_date_rules()
    {
        var client = await LoggedInClientAsync();
        var oldHabit = await CreateDailyHabitAsync(client);
        await BackdateAsync(oldHabit, days: 30);
        var newHabit = await CreateDailyHabitAsync(client);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync(CheckInUrl(oldHabit, Today.AddDays(-7)), null)).StatusCode);

        var tooOld = await client.PutAsync(CheckInUrl(oldHabit, Today.AddDays(-8)), null);
        Assert.Equal(HttpStatusCode.BadRequest, tooOld.StatusCode);
        Assert.Contains("até 7 dias atrás", await tooOld.Content.ReadAsStringAsync());

        var future = await client.PutAsync(CheckInUrl(oldHabit, Today.AddDays(1)), null);
        Assert.Equal(HttpStatusCode.BadRequest, future.StatusCode);
        Assert.Contains("datas futuras", await future.Content.ReadAsStringAsync());

        var beforeCreation = await client.PutAsync(CheckInUrl(newHabit, Today.AddDays(-1)), null);
        Assert.Equal(HttpStatusCode.BadRequest, beforeCreation.StatusCode);
        Assert.Contains("ainda não existia", await beforeCreation.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Archived_habits_leave_the_daily_screens_but_can_come_back()
    {
        var client = await LoggedInClientAsync();
        var habitId = await CreateDailyHabitAsync(client);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync($"/api/habits/{habitId}/archive", null)).StatusCode);

        Assert.Empty((await client.GetFromJsonAsync<HabitDto[]>("/api/habits"))!);
        Assert.Single((await client.GetFromJsonAsync<HabitDto[]>("/api/habits?archived=true"))!);
        Assert.Empty((await client.GetFromJsonAsync<AgendaDto>("/api/agenda"))!.Habits);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsync(CheckInUrl(habitId, Today), null)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync($"/api/habits/{habitId}/unarchive", null)).StatusCode);
        Assert.Single((await client.GetFromJsonAsync<HabitDto[]>("/api/habits"))!);
    }

    [Fact]
    public async Task Weekly_habit_shows_its_progress_in_the_agenda()
    {
        var client = await LoggedInClientAsync();
        var response = await client.PostAsJsonAsync("/api/habits",
            new { name = "Correr", color = "orange", frequencyType = "timesPerWeek", timesPerWeek = 1 });
        var habitId = (await response.Content.ReadFromJsonAsync<HabitDto>())!.Id;

        var before = Assert.Single((await client.GetFromJsonAsync<AgendaDto>("/api/agenda"))!.Habits);
        Assert.Equal(new WeekProgressDto(0, 1), before.WeekProgress);

        await client.PutAsync(CheckInUrl(habitId, Today), null);

        var after = Assert.Single((await client.GetFromJsonAsync<AgendaDto>("/api/agenda"))!.Habits);
        Assert.True(after.Done);
        Assert.Equal(new WeekProgressDto(1, 1), after.WeekProgress);
    }

    [Fact]
    public async Task Agenda_rejects_days_outside_the_window()
    {
        var client = await LoggedInClientAsync();

        var response = await client.GetAsync($"/api/agenda?date={Today.AddDays(-8):yyyy-MM-dd}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- Apoio ----------

    private async Task<HttpClient> LoggedInClientAsync()
    {
        var client = factory.CreateClient();
        var register = await client.PostAsJsonAsync("/api/auth/register",
            new { email = $"teste-{Guid.NewGuid():N}@ritmo.test", password = "senha-de-teste" });
        register.EnsureSuccessStatusCode();
        return client;
    }

    private static async Task<int> CreateDailyHabitAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/habits", new { name = "Ler", color = "green", frequencyType = "daily" });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<HabitDto>())!.Id;
    }

    /// <summary>Muda a data de criação direto no banco de teste, para simular um hábito antigo.</summary>
    private async Task BackdateAsync(int habitId, int days)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RitmoDbContext>();
        var createdOn = Today.AddDays(-days);
        await db.Habits.Where(h => h.Id == habitId).ExecuteUpdateAsync(s => s.SetProperty(h => h.CreatedOn, createdOn));
    }

    private static string CheckInUrl(int habitId, DateOnly date) => $"/api/habits/{habitId}/check-ins/{date:yyyy-MM-dd}";

    private record HabitDto(int Id, string Name, string FrequencyType, string[] WeekDays, bool IsArchived, int CurrentStreak);

    private record HabitDetailsDto(HabitDto Habit, int LongestStreak, double? CompletionRate30, DateOnly[] CheckIns);

    private record AgendaDto(DateOnly Date, AgendaItemDto[] Habits);

    private record AgendaItemDto(int Id, bool Done, WeekProgressDto? WeekProgress);

    private record WeekProgressDto(int Done, int Target);
}
