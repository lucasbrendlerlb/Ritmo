using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ritmo.Api.Habits;
using Ritmo.Domain;
using Ritmo.Domain.Habits;
using Ritmo.Infrastructure.Data;

namespace Ritmo.Api.Controllers;

/// <summary>Hábitos previstos para um dia: a tela "Hoje" e o registro de dias anteriores.</summary>
[ApiController]
[Authorize]
[Route("api/agenda")]
public class AgendaController(RitmoDbContext db, TimeProvider clock) : ControllerBase
{
    /// <summary>Sem <paramref name="date"/>, usa hoje (em Brasília). Aceita até 7 dias atrás.</summary>
    [HttpGet]
    public async Task<ActionResult<AgendaResponse>> Get([FromQuery] DateOnly? date)
    {
        var today = RitmoCalendar.Today(clock);
        var day = date ?? today;

        if (RitmoCalendar.ValidateRecordableDay(day, today) is { } error)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: error);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var query = db.Habits.Where(h => h.UserId == userId && !h.IsArchived && h.CreatedOn <= day);
        var habits = await query.AsNoTracking().OrderBy(h => h.Name).ToListAsync();

        // Basta carregar a semana do dia: é o que a meta semanal precisa.
        var weekStart = RitmoCalendar.StartOfWeek(day);
        var weekEnd = weekStart.AddDays(6);
        var checkIns = (await db.CheckIns
                .Where(c => query.Select(h => h.Id).Contains(c.HabitId) && c.Date >= weekStart && c.Date <= weekEnd)
                .Select(c => new { c.HabitId, c.Date })
                .ToListAsync())
            .ToLookup(c => c.HabitId, c => c.Date);

        var items = new List<AgendaItem>();
        foreach (var habit in habits)
        {
            var done = checkIns[habit.Id].ToHashSet();
            var doneThatDay = done.Contains(day);

            if (!habit.IsWeekly)
            {
                if (habit.IsScheduledOn(day))
                {
                    items.Add(new AgendaItem(habit.Id, habit.Name, habit.Color, habit.FrequencyType, doneThatDay, null));
                }

                continue;
            }

            // "X vezes por semana": aparece até a meta da semana ser atingida
            // (ou se foi feito nesse dia, para a pessoa poder desmarcar).
            var target = HabitStatistics.WeeklyTarget(habit, weekStart, habit.CreatedOn);
            var doneInWeek = HabitStatistics.CountInWeek(done, weekStart);
            if (doneThatDay || doneInWeek < target)
            {
                items.Add(new AgendaItem(
                    habit.Id, habit.Name, habit.Color, habit.FrequencyType, doneThatDay,
                    new WeekProgress(doneInWeek, target)));
            }
        }

        return new AgendaResponse(day, today, items);
    }
}
