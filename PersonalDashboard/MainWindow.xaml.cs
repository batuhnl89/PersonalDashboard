using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Microsoft.EntityFrameworkCore;
using PersonalDashboard.Data;
using PersonalDashboard.ViewModels;

namespace PersonalDashboard
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            using (var dbContext = new AppDbContext())
            {
                dbContext.Database.EnsureCreated();
                try { dbContext.Database.ExecuteSqlRaw("ALTER TABLE Tasks ADD COLUMN Description TEXT;"); } catch { }
                try { dbContext.Database.ExecuteSqlRaw("ALTER TABLE Tasks ADD COLUMN Priority INTEGER NOT NULL DEFAULT 1;"); } catch { }
                try { dbContext.Database.ExecuteSqlRaw("ALTER TABLE Tasks ADD COLUMN GoalId INTEGER;"); } catch { }
                try { dbContext.Database.ExecuteSqlRaw("ALTER TABLE Tasks ADD COLUMN CompletedAt TEXT;"); } catch { }
                try { dbContext.Database.ExecuteSqlRaw("ALTER TABLE Notes ADD COLUMN UpdatedAt TEXT;"); } catch { }
                try { dbContext.Database.ExecuteSqlRaw("ALTER TABLE Goals ADD COLUMN Description TEXT;"); } catch { }
                try { dbContext.Database.ExecuteSqlRaw("ALTER TABLE Goals ADD COLUMN ProgressMode INTEGER NOT NULL DEFAULT 0;"); } catch { }
                try
                {
                    dbContext.Database.ExecuteSqlRaw(@"
CREATE TABLE IF NOT EXISTS Milestones (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    GoalId INTEGER NOT NULL,
    Title TEXT NOT NULL,
    Description TEXT,
    Type INTEGER NOT NULL,
    IsCompleted INTEGER NOT NULL,
    CurrentValue INTEGER NOT NULL,
    TargetValue INTEGER NOT NULL,
    Unit TEXT,
    DueDate TEXT,
    SortOrder INTEGER NOT NULL,
    CreatedAt TEXT NOT NULL,
    CompletedAt TEXT,
    FOREIGN KEY (GoalId) REFERENCES Goals (Id) ON DELETE CASCADE
);");
                }
                catch { }
                try
                {
                    dbContext.Database.ExecuteSqlRaw(@"
CREATE TABLE IF NOT EXISTS MilestoneProgressEntries (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    MilestoneId INTEGER NOT NULL,
    EntryDate TEXT NOT NULL,
    CreatedAt TEXT NOT NULL,
    PreviousValue INTEGER NOT NULL,
    ChangeAmount INTEGER NOT NULL,
    NewValue INTEGER NOT NULL,
    EntryType INTEGER NOT NULL,
    Note TEXT,
    FOREIGN KEY (MilestoneId) REFERENCES Milestones (Id) ON DELETE CASCADE
);");
                }
                catch { }
                try { dbContext.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS IX_Milestones_GoalId ON Milestones (GoalId);"); } catch { }
                try { dbContext.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS IX_MilestoneProgressEntries_MilestoneId_EntryDate ON MilestoneProgressEntries (MilestoneId, EntryDate);"); } catch { }

                try
                {
                    dbContext.Database.ExecuteSqlRaw(@"
CREATE TABLE IF NOT EXISTS ChecklistItems (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    MilestoneId INTEGER NOT NULL,
    Text TEXT NOT NULL,
    IsCompleted INTEGER NOT NULL,
    CreatedAt TEXT NOT NULL,
    FOREIGN KEY (MilestoneId) REFERENCES Milestones (Id) ON DELETE CASCADE
);");
                }
                catch { }
                try { dbContext.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS IX_ChecklistItems_MilestoneId ON ChecklistItems (MilestoneId);"); } catch { }
                AppDbContext.EnsureHabitsSchema(dbContext);
            }

            InitializeComponent();

            var viewModel = new MainViewModel();
            DataContext = viewModel;

            Closed += (sender, e) => viewModel.Dispose();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeRestoreButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
