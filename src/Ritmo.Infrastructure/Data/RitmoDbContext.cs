using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Ritmo.Domain.Habits;

namespace Ritmo.Infrastructure.Data;

/// <summary>
/// Acesso ao banco. Herda de IdentityDbContext para incluir as tabelas de usuários (AspNetUsers etc.).
/// </summary>
public class RitmoDbContext(DbContextOptions<RitmoDbContext> options) : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Habit> Habits => Set<Habit>();
    public DbSet<CheckIn> CheckIns => Set<CheckIn>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Precisa vir primeiro: configura as tabelas do Identity.
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Habit>(habit =>
        {
            habit.Property(h => h.Name).HasMaxLength(Habit.NameMaxLength).IsRequired();
            habit.Property(h => h.Description).HasMaxLength(Habit.DescriptionMaxLength);

            // Enums gravados como texto ("Daily", "Green"): o banco fica legível
            // e reordenar o enum no código não corrompe os dados.
            habit.Property(h => h.Color).HasConversion<string>().HasMaxLength(20);
            habit.Property(h => h.FrequencyType).HasConversion<string>().HasMaxLength(20);

            // Apagar um usuário apaga os hábitos dele.
            habit.HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(h => h.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // As telas sempre filtram por dono e por arquivado.
            habit.HasIndex(h => new { h.UserId, h.IsArchived });
        });

        modelBuilder.Entity<CheckIn>(checkIn =>
        {
            // Apagar um hábito apaga os registros dele.
            checkIn.HasOne(c => c.Habit)
                .WithMany(h => h.CheckIns)
                .HasForeignKey(c => c.HabitId)
                .OnDelete(DeleteBehavior.Cascade);

            // Regra "no máximo um registro por hábito por dia", garantida pelo próprio banco.
            checkIn.HasIndex(c => new { c.HabitId, c.Date }).IsUnique();
        });
    }
}
