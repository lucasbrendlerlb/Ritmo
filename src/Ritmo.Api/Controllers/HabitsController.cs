using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ritmo.Api.Habits;
using Ritmo.Domain;
using Ritmo.Domain.Habits;
using Ritmo.Infrastructure.Data;

namespace Ritmo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/habits")]
public class HabitsController(RitmoDbContext db, TimeProvider clock) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private DateOnly Today => RitmoCalendar.Today(clock);

    /// <summary>"Meus hábitos": ativos por padrão; com ?archived=true, os arquivados.</summary>
    [HttpGet]
    public async Task<IReadOnlyList<HabitResponse>> List([FromQuery] bool archived = false)
    {
        var query = db.Habits.Where(h => h.UserId == UserId && h.IsArchived == archived);

        var habits = await query.AsNoTracking().OrderBy(h => h.Name).ToListAsync();
        var checkIns = await CheckInsByHabitAsync(query);
        var today = Today;

        return habits
            .Select(h => HabitResponse.From(h, HabitStatistics.CurrentStreak(h, checkIns(h.Id), today)))
            .ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<HabitDetailsResponse>> Get(int id)
    {
        var habit = await db.Habits.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id && h.UserId == UserId);
        if (habit is null)
        {
            return HabitNotFound();
        }

        var done = (await db.CheckIns.Where(c => c.HabitId == id).Select(c => c.Date).ToListAsync()).ToHashSet();
        var today = Today;
        var heatmapStart = today.AddYears(-1).AddDays(1);

        return new HabitDetailsResponse(
            today,
            HabitResponse.From(habit, HabitStatistics.CurrentStreak(habit, done, today)),
            HabitStatistics.LongestStreak(habit, done, today),
            HabitStatistics.CompletionRate(habit, done, today, days: 30),
            HabitStatistics.CompletionRate(habit, done, today, days: 90),
            done.Where(d => d >= heatmapStart).Order().ToList());
    }

    [HttpPost]
    public async Task<ActionResult<HabitResponse>> Create(HabitRequest request)
    {
        var habit = new Habit { UserId = UserId, CreatedOn = Today };
        request.ApplyTo(habit);

        db.Habits.Add(habit);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = habit.Id }, HabitResponse.From(habit, currentStreak: 0));
    }

    /// <summary>Edita o hábito. Uma nova frequência vale para as estatísticas de todo o período (limitação do MVP).</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, HabitRequest request)
    {
        var habit = await db.Habits.FirstOrDefaultAsync(h => h.Id == id && h.UserId == UserId);
        if (habit is null)
        {
            return HabitNotFound();
        }

        request.ApplyTo(habit);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id:int}/archive")]
    public Task<IActionResult> Archive(int id) => SetArchivedAsync(id, archived: true);

    [HttpPost("{id:int}/unarchive")]
    public Task<IActionResult> Unarchive(int id) => SetArchivedAsync(id, archived: false);

    /// <summary>Marca o hábito como feito no dia. Idempotente: marcar de novo não muda nada.</summary>
    [HttpPut("{id:int}/check-ins/{date}")]
    public async Task<IActionResult> CheckIn(int id, DateOnly date)
    {
        var habit = await db.Habits.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id && h.UserId == UserId);
        if (habit is null)
        {
            return HabitNotFound();
        }

        if (habit.ValidateCheckInDay(date, Today) is { } error)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: error);
        }

        if (await db.CheckIns.AnyAsync(c => c.HabitId == id && c.Date == date))
        {
            return NoContent();
        }

        db.CheckIns.Add(new CheckIn { HabitId = id, Date = date });
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Duas requisições simultâneas (um duplo clique, por exemplo): o índice único barrou a segunda.
            // Se o registro existe, o resultado é o esperado; se não, o erro era outro.
            if (!await db.CheckIns.AnyAsync(c => c.HabitId == id && c.Date == date))
            {
                throw;
            }
        }

        return NoContent();
    }

    /// <summary>Desmarca o hábito no dia. Idempotente: desmarcar de novo não muda nada.</summary>
    [HttpDelete("{id:int}/check-ins/{date}")]
    public async Task<IActionResult> UndoCheckIn(int id, DateOnly date)
    {
        var habit = await db.Habits.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id && h.UserId == UserId);
        if (habit is null)
        {
            return HabitNotFound();
        }

        if (habit.ValidateCheckInDay(date, Today) is { } error)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: error);
        }

        await db.CheckIns.Where(c => c.HabitId == id && c.Date == date).ExecuteDeleteAsync();
        return NoContent();
    }

    private async Task<IActionResult> SetArchivedAsync(int id, bool archived)
    {
        var habit = await db.Habits.FirstOrDefaultAsync(h => h.Id == id && h.UserId == UserId);
        if (habit is null)
        {
            return HabitNotFound();
        }

        habit.IsArchived = archived;
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Carrega numa consulta só os dias cumpridos de todos os hábitos da consulta.</summary>
    private async Task<Func<int, IReadOnlySet<DateOnly>>> CheckInsByHabitAsync(IQueryable<Habit> habits)
    {
        var rows = await db.CheckIns
            .Where(c => habits.Select(h => h.Id).Contains(c.HabitId))
            .Select(c => new { c.HabitId, c.Date })
            .ToListAsync();

        var byHabit = rows
            .GroupBy(r => r.HabitId)
            .ToDictionary(g => g.Key, g => (IReadOnlySet<DateOnly>)g.Select(r => r.Date).ToHashSet());

        return habitId => byHabit.TryGetValue(habitId, out var dates) ? dates : new HashSet<DateOnly>();
    }

    // Hábito de outra pessoa também responde 404: um 403 confirmaria que o id existe.
    private ObjectResult HabitNotFound() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Hábito não encontrado.");
}
