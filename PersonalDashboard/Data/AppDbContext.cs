using Microsoft.EntityFrameworkCore;
using PersonalDashboard.Models;
using System.IO;

namespace PersonalDashboard.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<TaskItem> Tasks { get; set; }
        public DbSet<HabitItem> Habits { get; set; }
        public DbSet<DailyProgressItem> DailyProgresses { get; set; }
        public DbSet<NoteItem> Notes { get; set; }
        public DbSet<GoalItem> Goals { get; set; }
        public DbSet<SubtaskItem> Subtasks { get; set; }
        public DbSet<MilestoneItem> Milestones { get; set; }
        public DbSet<MilestoneProgressEntry> MilestoneProgressEntries { get; set; }
        public DbSet<ChecklistItem> ChecklistItems { get; set; }
        public DbSet<DailyActivityItem> DailyActivities { get; set; }


        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            string appDataPath = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "PersonalDashboard");

            Directory.CreateDirectory(appDataPath);

            string dbPath = Path.Combine(
                appDataPath,
                "PersonalDashboard.db");

            optionsBuilder.UseSqlite($"Data Source={dbPath}");
        }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<HabitItem>()
                .Ignore(h => h.WeeklyProgress);

            modelBuilder.Entity<DailyProgressItem>()
                .HasOne<HabitItem>()
                .WithMany()
                .HasForeignKey(d => d.HabitItemId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<DailyProgressItem>()
                .HasIndex(d => new { d.HabitItemId, d.Date })
                .IsUnique();

            modelBuilder.Entity<MilestoneItem>()
                .HasOne(m => m.Goal)
                .WithMany(g => g.Milestones)
                .HasForeignKey(m => m.GoalId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MilestoneProgressEntry>()
                .HasOne(e => e.Milestone)
                .WithMany(m => m.ProgressEntries)
                .HasForeignKey(e => e.MilestoneId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MilestoneItem>()
                .HasIndex(m => m.GoalId);

            modelBuilder.Entity<ChecklistItem>()
                .HasOne(c => c.Milestone)
                .WithMany(m => m.ChecklistItems)
                .HasForeignKey(c => c.MilestoneId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ChecklistItem>()
                .HasIndex(c => c.MilestoneId);

            modelBuilder.Entity<MilestoneProgressEntry>()
                .HasIndex(e => new { e.MilestoneId, e.EntryDate });
        }

        public static void EnsureHabitsSchema(DbContext dbContext)
        {
            try { dbContext.Database.ExecuteSqlRaw("ALTER TABLE DailyProgresses ADD COLUMN Date TEXT NOT NULL DEFAULT '';"); } catch { }
            try
            {
                dbContext.Database.ExecuteSqlRaw("DELETE FROM DailyProgresses WHERE Date IS NULL OR Date = '';");
                dbContext.Database.ExecuteSqlRaw(@"
DELETE FROM DailyProgresses
WHERE Id NOT IN (
    SELECT MAX(Id)
    FROM DailyProgresses
    GROUP BY HabitItemId, Date
);");
            }
            catch { }
            try
            {
                dbContext.Database.ExecuteSqlRaw("CREATE UNIQUE INDEX IF NOT EXISTS IX_DailyProgresses_HabitItemId_Date ON DailyProgresses (HabitItemId, Date);");
            }
            catch { }
        }
    }
}
