using System;
using Microsoft.EntityFrameworkCore;
using PersonalDashboard.Data;
using PersonalDashboard.Models;

namespace PersonalDashboard.Services
{
    public interface IMilestoneProgressService
    {
        void CompleteChecklist(int milestoneId);
        void ReopenChecklist(int milestoneId);
        void AddProgress(int milestoneId, int amount, string? note = null);
        void CorrectTotal(int milestoneId, int newValue, string? note = null);
    }

    public class MilestoneProgressService : IMilestoneProgressService
    {
        public void CompleteChecklist(int milestoneId)
        {
            using var db = new AppDbContext();
            var milestone = db.Milestones.Find(milestoneId)
                ?? throw new InvalidOperationException("Milestone not found.");

            if (milestone.Type != MilestoneType.Checklist && milestone.Type != MilestoneType.Simple)
                throw new InvalidOperationException("Completion operations are only valid for Simple or Checklist milestones.");

            bool previousCompleted = milestone.IsCompleted;
            DateTime? previousCompletedAt = milestone.CompletedAt;

            using var transaction = db.Database.BeginTransaction();
            try
            {
                milestone.IsCompleted = true;
                milestone.CompletedAt = DateTime.Now;
                db.SaveChanges();
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                milestone.IsCompleted = previousCompleted;
                milestone.CompletedAt = previousCompletedAt;
                throw;
            }
        }

        public void ReopenChecklist(int milestoneId)
        {
            using var db = new AppDbContext();
            var milestone = db.Milestones.Find(milestoneId)
                ?? throw new InvalidOperationException("Milestone not found.");

            if (milestone.Type != MilestoneType.Checklist && milestone.Type != MilestoneType.Simple)
                throw new InvalidOperationException("Completion operations are only valid for Simple or Checklist milestones.");

            bool previousCompleted = milestone.IsCompleted;
            DateTime? previousCompletedAt = milestone.CompletedAt;

            using var transaction = db.Database.BeginTransaction();
            try
            {
                milestone.IsCompleted = false;
                milestone.CompletedAt = null;
                db.SaveChanges();
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                milestone.IsCompleted = previousCompleted;
                milestone.CompletedAt = previousCompletedAt;
                throw;
            }
        }

        public void AddProgress(int milestoneId, int amount, string? note = null)
        {
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Progress addition must be greater than zero.");

            using var db = new AppDbContext();
            var milestone = db.Milestones.Find(milestoneId)
                ?? throw new InvalidOperationException("Milestone not found.");

            if (milestone.Type != MilestoneType.Numeric)
                throw new InvalidOperationException("Progress operations are only valid for Numeric milestones.");

            if (milestone.TargetValue <= 0)
                throw new InvalidOperationException("Numeric milestone target must be greater than zero.");

            int previousValue = milestone.CurrentValue;
            int newValue = previousValue + amount;

            if (newValue > milestone.TargetValue)
                throw new InvalidOperationException("Progress addition exceeds the target value.");

            bool previousCompleted = milestone.IsCompleted;
            DateTime? previousCompletedAt = milestone.CompletedAt;

            using var transaction = db.Database.BeginTransaction();
            try
            {
                milestone.CurrentValue = newValue;
                milestone.IsCompleted = newValue >= milestone.TargetValue;
                milestone.CompletedAt = milestone.IsCompleted ? DateTime.Now : null;

                var entry = new MilestoneProgressEntry
                {
                    MilestoneId = milestoneId,
                    EntryDate = DateTime.Today,
                    CreatedAt = DateTime.Now,
                    PreviousValue = previousValue,
                    ChangeAmount = amount,
                    NewValue = newValue,
                    EntryType = MilestoneProgressEntryType.Addition,
                    Note = note
                };
                db.MilestoneProgressEntries.Add(entry);

                db.SaveChanges();
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                milestone.CurrentValue = previousValue;
                milestone.IsCompleted = previousCompleted;
                milestone.CompletedAt = previousCompletedAt;
                throw;
            }
        }

        public void CorrectTotal(int milestoneId, int newValue, string? note = null)
        {
            if (newValue < 0)
                throw new ArgumentOutOfRangeException(nameof(newValue), "Corrected total cannot be negative.");

            using var db = new AppDbContext();
            var milestone = db.Milestones.Find(milestoneId)
                ?? throw new InvalidOperationException("Milestone not found.");

            if (milestone.Type != MilestoneType.Numeric)
                throw new InvalidOperationException("Progress operations are only valid for Numeric milestones.");

            if (milestone.TargetValue <= 0)
                throw new InvalidOperationException("Numeric milestone target must be greater than zero.");

            if (newValue > milestone.TargetValue)
                throw new ArgumentOutOfRangeException(nameof(newValue), "Corrected total cannot exceed the target value.");

            int previousValue = milestone.CurrentValue;
            if (newValue == previousValue)
            {
                return;
            }

            bool previousCompleted = milestone.IsCompleted;
            DateTime? previousCompletedAt = milestone.CompletedAt;

            using var transaction = db.Database.BeginTransaction();
            try
            {
                milestone.CurrentValue = newValue;
                milestone.IsCompleted = newValue >= milestone.TargetValue;
                milestone.CompletedAt = milestone.IsCompleted ? DateTime.Now : null;

                var entry = new MilestoneProgressEntry
                {
                    MilestoneId = milestoneId,
                    EntryDate = DateTime.Today,
                    CreatedAt = DateTime.Now,
                    PreviousValue = previousValue,
                    ChangeAmount = newValue - previousValue,
                    NewValue = newValue,
                    EntryType = MilestoneProgressEntryType.Correction,
                    Note = note
                };
                db.MilestoneProgressEntries.Add(entry);

                db.SaveChanges();
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                milestone.CurrentValue = previousValue;
                milestone.IsCompleted = previousCompleted;
                milestone.CompletedAt = previousCompletedAt;
                throw;
            }
        }
    }
}
