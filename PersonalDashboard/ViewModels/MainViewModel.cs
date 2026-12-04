using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Threading;
using Microsoft.EntityFrameworkCore;
using PersonalDashboard.Commands;
using PersonalDashboard.Data;
using PersonalDashboard.Models;
using PersonalDashboard.Services;

namespace PersonalDashboard.ViewModels;

public class MainViewModel : INotifyPropertyChanged, IDisposable
{
	private readonly IDateTimeService _dateTimeService;

	private readonly DispatcherTimer? _timer;

	private readonly AppDbContext _dbContext = new AppDbContext();

	private readonly MilestoneProgressService _milestoneProgressService = new MilestoneProgressService();

	private DateTime _lastDate;

	private string? _lastGreeting;

	private string? _customGreeting;

	private DateTime _selectedDate = DateTime.Today;

	private string _newTaskTitle = string.Empty;

	private string _currentView = "Overview";

	private bool _isSidebarExpanded = true;

	private readonly HashSet<TaskItem> _subscribedTasks = new HashSet<TaskItem>();

	private readonly HashSet<TaskItem> _subscribedAllTasks = new HashSet<TaskItem>();

	private bool _isSavingTaskCompletion;

	private bool _isRevertingTaskCompletion;

	private bool _isUpdatingAutomaticGoalProgress;

	private string _goalFilter = "All";

	private GoalItem? _selectedGoal;

	private readonly HashSet<GoalItem> _subscribedGoals = new HashSet<GoalItem>();

	private readonly HashSet<HabitItem> _subscribedHabits = new HashSet<HabitItem>();

	private readonly HashSet<DailyProgressItem> _subscribedDailyProgressItems = new HashSet<DailyProgressItem>();

	private bool _isUpdatingHabitProgress;

	private bool _isRefreshingHabitStatistics;

	private DateTime _selectedHeatmapDate;

	private readonly HashSet<NoteItem> _subscribedNotes = new HashSet<NoteItem>();

	private bool _isDisposed;

	public string Greeting
	{
		get
		{
			return _customGreeting ?? _dateTimeService.GetGreeting(CurrentDateTime);
		}
		set
		{
			string text = (string.IsNullOrWhiteSpace(value) ? null : value);
			if (!(_customGreeting == text))
			{
				_customGreeting = text;
				_lastGreeting = Greeting;
				OnPropertyChanged("Greeting");
			}
		}
	}

	public DateTime CurrentDateTime => _dateTimeService.Now;

	public DateTime CurrentDate => _dateTimeService.Today;

	public string CurrentDayName => CurrentDate.ToString("dddd", CultureInfo.InvariantCulture);

	public string CurrentDateFormatted => CurrentDate.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture);

	public string CurrentDateShortFormatted => CurrentDate.ToString("dddd, d MMMM", CultureInfo.InvariantCulture);

	public string CurrentTimeFormatted => CurrentDateTime.ToString("HH:mm");

	public string CurrentTimeSecondsFormatted => CurrentDateTime.ToString("ss");

	public DateTime CurrentWeekStart => _dateTimeService.GetWeekStart(CurrentDate);

	public DateTime CurrentWeekEnd => _dateTimeService.GetWeekEnd(CurrentDate);

	public DateTime NextWeekStart => _dateTimeService.GetNextWeekStart(CurrentDate);

	public string CurrentWeekRange => _dateTimeService.GetWeekRangeString(CurrentDate);

	public int CurrentWeekNumber => _dateTimeService.GetIsoWeekOfYear(CurrentDate);

	public string CurrentWeekMeta => $"WEEK {_dateTimeService.GetIsoWeekOfYear(CurrentDate)} · {_dateTimeService.GetIsoYear(CurrentDate)}";

	public ObservableCollection<TaskItem> Tasks { get; }

	public ObservableCollection<TaskItem> AllTasks { get; } = new ObservableCollection<TaskItem>();

	public DateTime SelectedDate
	{
		get
		{
			return _selectedDate;
		}
		set
		{
			if (!(_selectedDate == value))
			{
				_selectedDate = value;
				OnPropertyChanged("SelectedDate");
				RefreshWeeklyPlanner();
			}
		}
	}

	public DateTime SelectedWeekStart => _dateTimeService.GetWeekStart(SelectedDate);

	public ObservableCollection<DaySummary> WeeklySummaries { get; } = new ObservableCollection<DaySummary>();

	public ObservableCollection<DayColumn> WeekColumns { get; } = new ObservableCollection<DayColumn>();

	public ObservableCollection<TaskItem> SelectedDayTasks { get; } = new ObservableCollection<TaskItem>();

	private string _taskSearchText = string.Empty;

	public string TaskSearchText
	{
		get => _taskSearchText;
		set
		{
			string normalized = value ?? string.Empty;
			if (_taskSearchText != normalized)
			{
				_taskSearchText = normalized;
				OnPropertyChanged();
				RefreshWeeklyPlanner();
			}
		}
	}

	private string _taskStatusFilter = "All";

	public string TaskStatusFilter
	{
		get => _taskStatusFilter;
		set
		{
			string normalized = string.IsNullOrWhiteSpace(value) ? "All" : value;
			if (_taskStatusFilter != normalized)
			{
				_taskStatusFilter = normalized;
				OnPropertyChanged();
				RefreshWeeklyPlanner();
			}
		}
	}

	public int WeeklyTotalTasks => WeeklySummaries.Sum((DaySummary d) => d.TaskCount);

	public int WeeklyCompletedTasks => WeeklySummaries.Sum((DaySummary d) => d.CompletedCount);

	public double WeeklyCompletionPercentage => (WeeklyTotalTasks == 0) ? 0.0 : ((double)WeeklyCompletedTasks / (double)WeeklyTotalTasks * 100.0);

	public RelayCommand PreviousWeekCommand { get; }

	public RelayCommand NextWeekCommand { get; }

	public RelayCommand GoToTodayCommand { get; }

	public RelayCommand SelectDayCommand { get; }

	public string NewTaskTitle
	{
		get
		{
			return _newTaskTitle;
		}
		set
		{
			if (!(_newTaskTitle == value))
			{
				_newTaskTitle = value;
				OnPropertyChanged("NewTaskTitle");
			}
		}
	}

	public string CurrentView
	{
		get
		{
			return _currentView;
		}
		set
		{
			if (!(_currentView == value))
			{
				_currentView = value;
				OnPropertyChanged("CurrentView");
			}
		}
	}

	public bool IsSidebarExpanded
	{
		get
		{
			return _isSidebarExpanded;
		}
		set
		{
			if (_isSidebarExpanded != value)
			{
				_isSidebarExpanded = value;
				OnPropertyChanged("IsSidebarExpanded");
			}
		}
	}

	public RelayCommand ToggleSidebarCommand { get; }

	public RelayCommand NavigateCommand { get; }

	public RelayCommand AddTaskCommand { get; }

	public RelayCommand DeleteTaskCommand { get; }

	public RelayCommand ToggleTaskCompletedCommand { get; }

	public ObservableCollection<TaskItem> OverdueTasks { get; } = new ObservableCollection<TaskItem>();

	public ObservableCollection<TaskItem> TodayTasks { get; } = new ObservableCollection<TaskItem>();

	public ObservableCollection<TaskItem> ThisWeekTasks { get; } = new ObservableCollection<TaskItem>();

	public ObservableCollection<TaskItem> LaterTasks { get; } = new ObservableCollection<TaskItem>();

	public ObservableCollection<TaskItem> Top3Tasks { get; } = new ObservableCollection<TaskItem>();

	public string TodayDateDisplay => DateTime.Today.ToString("dddd, dd MMMM", CultureInfo.InvariantCulture);

	public double TimeProgressPercentage { get; private set; }

	public ObservableCollection<WeekDayItem> WeekDays { get; } = new ObservableCollection<WeekDayItem>();

	public ObservableCollection<DailyActivityItem> Past7DaysActivity { get; } = new ObservableCollection<DailyActivityItem>();

	private bool _hasPast7DaysActivity;

	public bool HasPast7DaysActivity
	{
		get => _hasPast7DaysActivity;
		private set
		{
			if (_hasPast7DaysActivity != value)
			{
				_hasPast7DaysActivity = value;
				OnPropertyChanged();
			}
		}
	}

	public int OverdueTasksCount => Enumerable.Count(OverdueTasks);

	public int TodayTasksCount => Enumerable.Count(TodayTasks);

	public int ThisWeekTasksCount => Enumerable.Count(ThisWeekTasks);

	public int LaterTasksCount => Enumerable.Count(LaterTasks);

	public int TotalTasks => AllTasks.Count;

	public int CompletedTasksCount => Enumerable.Count(AllTasks, (TaskItem task) => task.IsCompleted);

	public int CompletionPercentage => (TotalTasks != 0) ? (CompletedTasksCount * 100 / TotalTasks) : 0;

	public ObservableCollection<GoalItem> Goals { get; }

	public ObservableCollection<GoalItem> Top3Goals { get; } = new ObservableCollection<GoalItem>();

	public RelayCommand AddMilestoneCommand { get; }

	public RelayCommand DeleteMilestoneCommand { get; }

	public RelayCommand UpdateMilestoneCommand { get; }

	public RelayCommand CompleteMilestoneCommand { get; }

	public RelayCommand ReopenMilestoneCommand { get; }

	public RelayCommand AddMilestoneProgressCommand { get; }

	public RelayCommand CorrectMilestoneTotalCommand { get; }

	public RelayCommand MilestonePlusCommand { get; }

	public RelayCommand MilestoneMinusCommand { get; }

	public RelayCommand MilestoneSetProgressCommand { get; }

	public RelayCommand AddChecklistItemCommand { get; }

	public RelayCommand ToggleChecklistItemCommand { get; }

	public RelayCommand DeleteChecklistItemCommand { get; }

	public string GoalFilter
	{
		get
		{
			return _goalFilter;
		}
		set
		{
			if (!(_goalFilter == value))
			{
				_goalFilter = value;
				OnPropertyChanged("GoalFilter");
			}
		}
	}

	public GoalItem? SelectedGoal
	{
		get
		{
			return _selectedGoal;
		}
		set
		{
			if (_selectedGoal != value)
			{
				_selectedGoal = value;
				OnPropertyChanged("SelectedGoal");
				RefreshSelectedGoalTasks();
			}
		}
	}

	public ObservableCollection<TaskItem> SelectedGoalTasks { get; } = new ObservableCollection<TaskItem>();

	public RelayCommand ViewTaskInTasksCommand { get; }

	public RelayCommand SelectGoalCommand { get; }

	public int TotalGoals => Goals.Count;

	public int GoalsCount => TotalGoals;

	public int ActiveGoalsCount => Enumerable.Count(Goals, (GoalItem g) => !g.IsCompleted && g.Progress < 100 && (!g.DueDate.HasValue || !(g.DueDate.Value.Date < DateTime.Today)));

	public int CompletedGoalsCount => Enumerable.Count(Goals, (GoalItem g) => g.IsCompleted || g.Progress >= 100);

	public int AverageGoalProgress => (Goals.Count != 0) ? ((int)Math.Round(Goals.Average((GoalItem g) => g.Progress))) : 0;

	public ObservableCollection<HabitItem> Habits { get; }

	public RelayCommand AddHabitCommand { get; }

	public RelayCommand UpdateHabitCommand { get; }

	public RelayCommand DeleteHabitCommand { get; }

	public RelayCommand ToggleHabitDayCommand { get; }

	public int TotalHabits => Habits.Count;

	public int HabitsCount => TotalHabits;

	public int HabitsCompletedTodayCount => Enumerable.Count(Habits, (HabitItem h) => h.IsCompletedToday);

	public int TotalHabitsCompletedThisWeek => Habits.Sum((HabitItem h) => Math.Max(0, h.CompletedThisWeek));

	public int TotalHabitsTargetThisWeek => Habits.Sum((HabitItem h) => Math.Max(0, h.TargetThisWeek));

	public double HabitsTodayCompletionPercentage => (TotalHabits > 0) ? ((double)HabitsCompletedTodayCount / TotalHabits * 100.0) : 0.0;

	public double HabitsWeeklyCompletionPercentage => (TotalHabitsTargetThisWeek > 0) ? Math.Min(100.0, (double)TotalHabitsCompletedThisWeek / TotalHabitsTargetThisWeek * 100.0) : 0.0;

	public int CurrentHabitStreak => (Habits.Count > 0) ? Habits.Max((HabitItem h) => h.CurrentStreak) : 0;

	public int LongestHabitStreak => (Habits.Count > 0) ? Habits.Max((HabitItem h) => h.LongestStreak) : 0;

	public string HabitsStreakSummaryDisplay => $"CURRENT STREAK: {CurrentHabitStreak}D · BEST: {LongestHabitStreak}D";

	public ObservableCollection<HabitHeatmapDay> Past30DaysHeatmap { get; } = new ObservableCollection<HabitHeatmapDay>();

	public DateTime SelectedHeatmapDate => _selectedHeatmapDate;

	public string SelectedHeatmapDateDisplay => (_selectedHeatmapDate == default(DateTime)) ? string.Empty : _selectedHeatmapDate.ToString("dddd, dd MMM yyyy", CultureInfo.InvariantCulture);

	public ObservableCollection<HabitDayDetailItem> SelectedDayCompletedHabits { get; } = new ObservableCollection<HabitDayDetailItem>();

	public ObservableCollection<HabitDayDetailItem> SelectedDayIncompleteHabits { get; } = new ObservableCollection<HabitDayDetailItem>();

	public int SelectedDayCompletedCount => SelectedDayCompletedHabits.Count;

	public int SelectedDayIncompleteCount => SelectedDayIncompleteHabits.Count;

	public int SelectedDayTotalCount => SelectedDayCompletedCount + SelectedDayIncompleteCount;

	public double SelectedDayCompletionPercentage => (SelectedDayTotalCount > 0) ? ((double)SelectedDayCompletedCount / SelectedDayTotalCount * 100.0) : 0.0;

	public bool SelectedDayHasRecordedHabits => SelectedDayTotalCount > 0;

	public ObservableCollection<NoteItem> Notes { get; }

	public RelayCommand AddNoteCommand { get; }

	public RelayCommand UpdateNoteCommand { get; }

	public RelayCommand DeleteNoteCommand { get; }

	public RelayCommand TogglePinCommand { get; }

	private NoteItem? _selectedNote;

	public NoteItem? SelectedNote
	{
		get => _selectedNote;
		set
		{
			if (_selectedNote != value)
			{
				_selectedNote = value;
				OnPropertyChanged();
			}
		}
	}

	public RelayCommand OpenNoteCommand { get; }

	public RelayCommand OpenGoalCommand { get; }

	public RelayCommand MoveTaskToTodayCommand { get; }

	public int TotalNotes => Notes.Count;

	public int NotesCount => TotalNotes;

	public int PinnedNotesCount => PinnedNotes.Count();

	public int ThisWeekNotesCount => ThisWeekNotes.Count();

	public int RecentNotesCount => RecentNotes.Count();

	public IEnumerable<NoteItem> PinnedNotes => Notes.Where((NoteItem n) => n.IsPinned).OrderByDescending((NoteItem n) => n.CreatedAt).ThenByDescending((NoteItem n) => n.Id);

	public IEnumerable<NoteItem> ThisWeekNotes => Notes.Where((NoteItem n) => !n.IsPinned && n.CreatedAt.Date >= CurrentWeekStart && n.CreatedAt.Date < NextWeekStart).OrderByDescending((NoteItem n) => n.CreatedAt).ThenByDescending((NoteItem n) => n.Id);

	public IEnumerable<NoteItem> RecentNotes => Notes.Where((NoteItem n) => !n.IsPinned).OrderByDescending((NoteItem n) => n.CreatedAt).ThenByDescending((NoteItem n) => n.Id);

	public event PropertyChangedEventHandler? PropertyChanged;

	public MainViewModel()
		: this(new DateTimeService())
	{
	}

	public MainViewModel(IDateTimeService dateTimeService, bool enableTimer = true)
	{
		_dateTimeService = dateTimeService ?? throw new ArgumentNullException("dateTimeService");
		_lastDate = _dateTimeService.Today;
		_lastGreeting = Greeting;
		DateTime today = _dateTimeService.Today;
		Tasks = new ObservableCollection<TaskItem>
		{
			new TaskItem
			{
				Title = "Finish WPF layout",
				Project = "LEARNING",
				IsUrgent = true,
				DueDate = today.AddDays(-1.0)
			},
			new TaskItem
			{
				Title = "Review C# basics",
				Project = "PERSONAL",
				IsUrgent = false,
				DueDate = today
			}
		};
		Goals = new ObservableCollection<GoalItem>();
		Habits = new ObservableCollection<HabitItem>();
		int num2 = (int)((DateTime.Today.DayOfWeek == DayOfWeek.Sunday) ? DayOfWeek.Saturday : (DateTime.Today.DayOfWeek - 1));
		double[] array = new double[7] { 14.0, 24.0, 18.0, 30.0, 12.0, 7.0, 20.0 };
		string[] array2 = new string[7] { "M", "T", "W", "T", "F", "S", "S" };
		for (int num3 = 0; num3 < 7; num3++)
		{
			WeekDays.Add(new WeekDayItem
			{
				Label = array2[num3],
				BarHeight = array[num3],
				IsToday = (num3 == num2)
			});
		}
		for (int num4 = 6; num4 >= 0; num4--)
		{
			DateTime date = CurrentDate.Date.AddDays(-num4);
			Past7DaysActivity.Add(new DailyActivityItem
			{
				Date = date,
				DayLabel = date.ToString("ddd", CultureInfo.InvariantCulture).Substring(0, 1),
				Score = 2.0,
				IsToday = (num4 == 0)
			});
		}
		UpdateTodayActivityScore();
		Notes = new ObservableCollection<NoteItem>();
		ToggleTaskCompletedCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is TaskItem taskItem)
			{
				taskItem.IsCompleted = !taskItem.IsCompleted;
			}
		});
		NavigateCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is string currentView)
			{
				CurrentView = currentView;
			}
		});
		SelectGoalCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is GoalItem goalItem)
			{
				foreach (GoalItem goal in Goals)
				{
					goal.IsSelected = false;
				}
				goalItem.IsSelected = true;
				SelectedGoal = goalItem;
			}
		});
		ViewTaskInTasksCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is TaskItem taskItem)
			{
				CurrentView = "Tasks";
				if (taskItem.DueDate.HasValue)
				{
					SelectedDate = taskItem.DueDate.Value;
				}
			}
		});
		ToggleSidebarCommand = new RelayCommand((object? parameter) =>
		{
			IsSidebarExpanded = !IsSidebarExpanded;
		});
		OpenNoteCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is NoteItem noteItem)
			{
				SelectedNote = noteItem;
			}
			CurrentView = "Notes";
		});
		OpenGoalCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is GoalItem goalItem)
			{
				foreach (GoalItem g in Goals)
				{
					g.IsSelected = false;
				}
				goalItem.IsSelected = true;
				SelectedGoal = goalItem;
			}
			CurrentView = "Goals";
		});
		MoveTaskToTodayCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is TaskItem taskItem)
			{
				taskItem.DueDate = CurrentDate;
				try
				{
					_dbContext.Entry(taskItem).Property((TaskItem t) => t.DueDate).IsModified = true;
					_dbContext.SaveChanges();
				}
				catch (Exception ex)
				{
					System.Diagnostics.Debug.WriteLine($"Failed to move task to today: {ex.Message}");
				}
				RefreshAllGroupsAndStatistics();
				RefreshWeeklyPlanner();
			}
		});
		MilestonePlusCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is MilestoneItem { Type: MilestoneType.Numeric, TargetValue: >0 } milestoneItem && milestoneItem.CurrentValue < milestoneItem.TargetValue)
			{
				_milestoneProgressService.AddProgress(milestoneItem.Id, 1);
				SyncMilestoneAfterServiceUpdate(milestoneItem, milestoneItem.CurrentValue + 1);
			}
		});
		MilestoneMinusCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is MilestoneItem { Type: MilestoneType.Numeric, CurrentValue: >0 } milestoneItem)
			{
				int newValue = milestoneItem.CurrentValue - 1;
				_milestoneProgressService.CorrectTotal(milestoneItem.Id, newValue);
				SyncMilestoneAfterServiceUpdate(milestoneItem, newValue);
			}
		});
		MilestoneSetProgressCommand = new RelayCommand((object? parameter) =>
		{
			MilestoneCorrectionRequest? request = parameter as MilestoneCorrectionRequest;
			if (request != null)
			{
				MilestoneItem? milestoneItem = Goals.SelectMany((GoalItem g) => g.Milestones).FirstOrDefault((MilestoneItem m) => m.Id == request.MilestoneId);
				if (milestoneItem != null && milestoneItem.TargetValue > 0 && request.NewValue >= 0 && request.NewValue <= milestoneItem.TargetValue)
				{
					if (milestoneItem.CurrentValue != request.NewValue)
					{
						_milestoneProgressService.CorrectTotal(milestoneItem.Id, request.NewValue, request.Note);
						SyncMilestoneAfterServiceUpdate(milestoneItem, request.NewValue);
					}
				}
			}
		});
		PreviousWeekCommand = new RelayCommand((object? parameter) =>
		{
			SelectedDate = SelectedDate.AddDays(-7.0);
		});
		NextWeekCommand = new RelayCommand((object? parameter) =>
		{
			SelectedDate = SelectedDate.AddDays(7.0);
		});
		GoToTodayCommand = new RelayCommand((object? parameter) =>
		{
			SelectedDate = DateTime.Today;
		});
		AddMilestoneCommand = new RelayCommand((object? parameter) =>
		{
			MilestoneItem milestone = null;
			if (parameter is MilestoneItem milestoneItem)
			{
				milestone = milestoneItem;
			}
			else if (parameter is GoalItem goalItem)
			{
				milestone = new MilestoneItem
				{
					GoalId = goalItem.Id,
					Title = "New Milestone",
					Type = MilestoneType.Checklist,
					SortOrder = goalItem.Milestones.Count,
					CreatedAt = DateTime.Now
				};
			}
			if (milestone == null)
			{
				return;
			}
			if (milestone.GoalId == 0 && parameter is GoalItem goalItem2)
			{
				milestone.GoalId = goalItem2.Id;
			}
			if (milestone.SortOrder == 0 && milestone.Id == 0)
			{
				milestone.SortOrder = Goals.FirstOrDefault((GoalItem x) => x.Id == milestone.GoalId)?.Milestones.Count ?? 0;
			}
			try
			{
				_dbContext.Milestones.Add(milestone);
				_dbContext.SaveChanges();
				GoalItem goalItem3 = Goals.FirstOrDefault((GoalItem x) => x.Id == milestone.GoalId);
				if (goalItem3 != null && !goalItem3.Milestones.Contains(milestone))
				{
					goalItem3.Milestones.Add(milestone);
				}
			}
			catch
			{
				_dbContext.Entry(milestone).State = EntityState.Detached;
				throw;
			}
		});
		DeleteMilestoneCommand = new RelayCommand((object? parameter) =>
		{
			MilestoneItem milestone = parameter as MilestoneItem;
			if (milestone == null)
			{
				return;
			}
			try
			{
				_dbContext.Milestones.Remove(milestone);
				_dbContext.SaveChanges();
				Goals.FirstOrDefault((GoalItem g) => g.Id == milestone.GoalId)?.Milestones.Remove(milestone);
				UpdateTodayActivityScore();
			}
			catch
			{
				try
				{
					if (milestone.ChecklistItems != null)
					{
						foreach (var item in milestone.ChecklistItems)
						{
							var itemEntry = _dbContext.Entry(item);
							if (itemEntry.State == EntityState.Deleted)
							{
								itemEntry.State = item.Id > 0 ? EntityState.Unchanged : EntityState.Detached;
							}
						}
					}
					var entry = _dbContext.Entry(milestone);
					if (entry.State == EntityState.Deleted)
					{
						entry.State = milestone.Id > 0 ? EntityState.Unchanged : EntityState.Detached;
					}
				}
				catch
				{
					try { _dbContext.Entry(milestone).State = EntityState.Detached; } catch { }
				}
				throw;
			}
		});
		UpdateMilestoneCommand = new RelayCommand((object? parameter) =>
		{
			if (!(parameter is MilestoneItem entity))
			{
				return;
			}
			try
			{
				_dbContext.Milestones.Update(entity);
				_dbContext.SaveChanges();
				UpdateTodayActivityScore();
			}
			catch
			{
				throw;
			}
		});
		AddChecklistItemCommand = new RelayCommand((object? parameter) =>
		{
			ChecklistItem item = parameter as ChecklistItem;
			if (item == null)
			{
				return;
			}
			try
			{
				MilestoneItem milestoneItem = item.Milestone ?? Goals.SelectMany((GoalItem g) => g.Milestones).FirstOrDefault((MilestoneItem m) => m.Id == item.MilestoneId);
				if (milestoneItem != null)
				{
					milestoneItem.ChecklistItems.Add(item);
					_dbContext.ChecklistItems.Add(item);
					milestoneItem.IsCompleted = false;
					_dbContext.SaveChanges();
					UpdateTodayActivityScore();
				}
			}
			catch
			{
				_dbContext.Entry(item).State = EntityState.Detached;
				throw;
			}
		});
		ToggleChecklistItemCommand = new RelayCommand((object? parameter) =>
		{
			ChecklistItem item = parameter as ChecklistItem;
			if (item != null)
			{
				MilestoneItem milestoneItem = item.Milestone ?? Goals.SelectMany((GoalItem g) => g.Milestones).FirstOrDefault((MilestoneItem m) => m.Id == item.MilestoneId);
				if (milestoneItem != null)
				{
					milestoneItem.IsCompleted = milestoneItem.ChecklistItems.Count > 0 && milestoneItem.ChecklistItems.All((ChecklistItem i) => i.IsCompleted);
					_dbContext.SaveChanges();
					UpdateTodayActivityScore();
				}
			}
		});
		DeleteChecklistItemCommand = new RelayCommand((object? parameter) =>
		{
			ChecklistItem item = parameter as ChecklistItem;
			if (item != null)
			{
				MilestoneItem milestoneItem = item.Milestone ?? Goals.SelectMany((GoalItem g) => g.Milestones).FirstOrDefault((MilestoneItem m) => m.Id == item.MilestoneId);
				milestoneItem?.ChecklistItems.Remove(item);
				if (milestoneItem != null)
				{
					milestoneItem.IsCompleted = milestoneItem.ChecklistItems.Count > 0 && milestoneItem.ChecklistItems.All((ChecklistItem i) => i.IsCompleted);
				}
				try
				{
					_dbContext.ChecklistItems.Remove(item);
					_dbContext.SaveChanges();
				}
				catch
				{
					throw;
				}
				UpdateTodayActivityScore();
			}
		});
		CompleteMilestoneCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is MilestoneItem { Id: var id } milestoneItem)
			{
				_milestoneProgressService.CompleteChecklist(id);
				SyncChecklistCompletionAfterServiceUpdate(milestoneItem, true);
				UpdateTodayActivityScore();
			}
		});
		ReopenMilestoneCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is MilestoneItem { Id: var id } milestoneItem)
			{
				_milestoneProgressService.ReopenChecklist(id);
				SyncChecklistCompletionAfterServiceUpdate(milestoneItem, false);
				UpdateTodayActivityScore();
			}
		});
		AddMilestoneProgressCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is MilestoneProgressRequest milestoneProgressRequest)
			{
				_milestoneProgressService.AddProgress(milestoneProgressRequest.MilestoneId, milestoneProgressRequest.Amount, milestoneProgressRequest.Note);
				MilestoneItem? milestoneItem = Goals.SelectMany((GoalItem g) => g.Milestones).FirstOrDefault((MilestoneItem m) => m.Id == milestoneProgressRequest.MilestoneId)
					?? _dbContext.Milestones.Find(milestoneProgressRequest.MilestoneId);
				if (milestoneItem != null)
				{
					SyncMilestoneAfterServiceUpdate(milestoneItem, milestoneItem.CurrentValue + milestoneProgressRequest.Amount);
				}
			}
		});
		CorrectMilestoneTotalCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is MilestoneCorrectionRequest milestoneCorrectionRequest)
			{
				_milestoneProgressService.CorrectTotal(milestoneCorrectionRequest.MilestoneId, milestoneCorrectionRequest.NewValue, milestoneCorrectionRequest.Note);
				MilestoneItem? milestoneItem = Goals.SelectMany((GoalItem g) => g.Milestones).FirstOrDefault((MilestoneItem m) => m.Id == milestoneCorrectionRequest.MilestoneId)
					?? _dbContext.Milestones.Find(milestoneCorrectionRequest.MilestoneId);
				if (milestoneItem != null)
				{
					SyncMilestoneAfterServiceUpdate(milestoneItem, milestoneCorrectionRequest.NewValue);
				}
			}
		});
		SelectDayCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is DateTime selectedDate)
			{
				SelectedDate = selectedDate;
			}
		});
		AddTaskCommand = new RelayCommand((object? parameter) =>
		{
			if (!string.IsNullOrWhiteSpace(NewTaskTitle))
			{
				TaskItem taskItem = new TaskItem
				{
					Title = NewTaskTitle,
					IsCompleted = false
				};
				_dbContext.Tasks.Add(taskItem);
				_dbContext.SaveChanges();
				AllTasks.Add(taskItem);
				NewTaskTitle = string.Empty;
				RefreshWeeklyPlanner();
			}
		});
		DeleteTaskCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is TaskItem taskItem)
			{
				_dbContext.Tasks.Remove(taskItem);
				_dbContext.SaveChanges();
				AllTasks.Remove(taskItem);
				RefreshWeeklyPlanner();
			}
		});
		AddNoteCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is NoteItem noteItem)
			{
				AddNote(noteItem);
			}
		});
		UpdateNoteCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is NoteItem noteItem)
			{
				UpdateNote(noteItem);
			}
		});
		DeleteNoteCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is NoteItem noteItem)
			{
				DeleteNote(noteItem);
			}
		});
		TogglePinCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is NoteItem noteItem)
			{
				TogglePin(noteItem);
			}
		});
		AddHabitCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is HabitItem habitItem)
			{
				AddHabit(habitItem);
			}
		});
		UpdateHabitCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is HabitItem habitItem)
			{
				UpdateHabit(habitItem);
			}
		});
		DeleteHabitCommand = new RelayCommand((object? parameter) =>
		{
			if (parameter is HabitItem habitItem)
			{
				DeleteHabit(habitItem);
			}
		});
		ToggleHabitDayCommand = new RelayCommand((object? parameter) =>
		{
			try
			{
				if (parameter is DailyProgressItem progressItem)
				{
					progressItem.IsCompleted = !progressItem.IsCompleted;
				}
				else if (parameter is HabitItem habitItem)
				{
					ToggleHabitDay(habitItem, CurrentDate);
				}
				else if (parameter is ValueTuple<HabitItem, DateTime> tuple)
				{
					ToggleHabitDay(tuple.Item1, tuple.Item2);
				}
			}
			catch (Exception ex)
			{
				MessageBox.Show("Failed to save habit progress: " + ex.Message, "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
			}
		});
		LoadTasksFromDb();
		LoadGoalsFromDb();
		LoadNotesFromDb();
		LoadHabitsFromDb();
		AllTasks.CollectionChanged += AllTasks_CollectionChanged;
		SynchronizeAllTaskSubscriptions();
		RefreshAllGroupsAndStatistics();
		Tasks.CollectionChanged += Tasks_CollectionChanged;
		SynchronizeTaskSubscriptions();
		Goals.CollectionChanged += Goals_CollectionChanged;
		SynchronizeGoalSubscriptions();
		Habits.CollectionChanged += Habits_CollectionChanged;
		SynchronizeHabitSubscriptions();
		Notes.CollectionChanged += Notes_CollectionChanged;
		SynchronizeNoteSubscriptions();
		if (enableTimer)
		{
			_timer = new DispatcherTimer((DispatcherPriority)4)
			{
				Interval = TimeSpan.FromSeconds(1.0)
			};
			_timer.Tick += Timer_Tick;
			_timer.Start();
		}
	}

	private void Timer_Tick(object? sender, EventArgs e)
	{
		UpdateDateTimeAndGreeting();
	}

	public void UpdateDateTimeAndGreeting()
	{
		OnPropertyChanged("CurrentDateTime");
		OnPropertyChanged("CurrentTimeFormatted");
		OnPropertyChanged("CurrentTimeSecondsFormatted");
		TimeProgressPercentage = DateTime.Now.TimeOfDay.TotalSeconds / 86400.0 * 100.0;
		OnPropertyChanged("TimeProgressPercentage");
		string greeting = Greeting;
		if (greeting != _lastGreeting)
		{
			_lastGreeting = greeting;
			OnPropertyChanged("Greeting");
		}
		DateTime today = _dateTimeService.Today;
		if (!(today != _lastDate))
		{
			return;
		}
		_lastDate = today;
		OnPropertyChanged("CurrentDate");
		OnPropertyChanged("TodayDateDisplay");
		int num = (int)((today.DayOfWeek == DayOfWeek.Sunday) ? DayOfWeek.Saturday : (today.DayOfWeek - 1));
		RefreshAllHabitsWeeklyProgress(Habits, persistSummaryChanges: true);
		foreach (WeekDayItem weekDay in WeekDays)
		{
			weekDay.IsToday = WeekDays.IndexOf(weekDay) == num;
		}
		OnPropertyChanged("CurrentDayName");
		OnPropertyChanged("CurrentDateFormatted");
		OnPropertyChanged("CurrentDateShortFormatted");
		OnPropertyChanged("CurrentWeekStart");
		OnPropertyChanged("CurrentWeekEnd");
		OnPropertyChanged("NextWeekStart");
		OnPropertyChanged("CurrentWeekRange");
		OnPropertyChanged("CurrentWeekNumber");
		OnPropertyChanged("CurrentWeekMeta");
		RefreshAllGroupsAndStatistics();
		RefreshNoteStatistics();
		RefreshHabitStatistics();
	}

	private void Tasks_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		SynchronizeTaskSubscriptions();
		RefreshAllGroupsAndStatistics();
	}

	private void SynchronizeTaskSubscriptions()
	{
		HashSet<TaskItem> hashSet = new HashSet<TaskItem>(Tasks);
		foreach (TaskItem item in _subscribedTasks.ToList())
		{
			if (!hashSet.Contains(item))
			{
				item.PropertyChanged -= Task_PropertyChanged;
				_subscribedTasks.Remove(item);
			}
		}
		foreach (TaskItem item2 in hashSet)
		{
			if (_subscribedTasks.Add(item2))
			{
				item2.PropertyChanged += Task_PropertyChanged;
			}
		}
	}

	private void Task_PropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		RefreshAllGroupsAndStatistics();
		RefreshWeeklyPlanner();
	}

	private void AllTasks_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		SynchronizeAllTaskSubscriptions();
		RefreshAllGroupsAndStatistics();
		RefreshWeeklyPlanner();
		UpdateAutomaticGoalProgress();
		RefreshSelectedGoalTasks();
	}

	private void SynchronizeAllTaskSubscriptions()
	{
		HashSet<TaskItem> hashSet = new HashSet<TaskItem>(AllTasks);
		foreach (TaskItem item in _subscribedAllTasks.ToList())
		{
			if (!hashSet.Contains(item))
			{
				item.PropertyChanged -= AllTask_PropertyChanged;
				_subscribedAllTasks.Remove(item);
			}
		}
		foreach (TaskItem item2 in hashSet)
		{
			if (_subscribedAllTasks.Add(item2))
			{
				item2.PropertyChanged += AllTask_PropertyChanged;
			}
		}
	}

	private void AllTask_PropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName == "IsCompleted" && sender is TaskItem taskItem)
		{
			if (_isRevertingTaskCompletion)
			{
				_isRevertingTaskCompletion = false;
			}
			else if (!_isSavingTaskCompletion)
			{
				_isSavingTaskCompletion = true;
				try
				{
					_dbContext.Entry(taskItem).Property((TaskItem t) => t.IsCompleted).IsModified = true;
					_dbContext.Entry(taskItem).Property((TaskItem t) => t.CompletedAt).IsModified = true;
					_dbContext.SaveChanges();
				}
				catch (Exception ex)
				{
					_isRevertingTaskCompletion = true;
					taskItem.IsCompleted = !taskItem.IsCompleted;
					MessageBox.Show("Failed to save task: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
				}
				finally
				{
					_isSavingTaskCompletion = false;
				}
			}
		}
		RefreshAllGroupsAndStatistics();
		RefreshWeeklyPlanner();
		UpdateAutomaticGoalProgress();
		RefreshSelectedGoalTasks();
	}

	private void LoadTasksFromDb()
	{
		AllTasks.Clear();
		foreach (TaskItem item in _dbContext.Tasks.ToList())
		{
			AllTasks.Add(item);
		}
		RefreshWeeklyPlanner();
	}

	private void LoadGoalsFromDb()
	{
		Goals.Clear();
		foreach (GoalItem item in (from g in _dbContext.Goals.Include((GoalItem g) => g.Milestones).ThenInclude((MilestoneItem m) => m.ChecklistItems)
			orderby g.Id
			select g).ToList())
		{
			List<MilestoneItem> list = item.Milestones.OrderBy((MilestoneItem m) => m.SortOrder).ToList();
			item.Milestones = new ObservableCollection<MilestoneItem>(list);
			Goals.Add(item);
		}
		RefreshGoalStatistics();
		RefreshSelectedGoalTasks();
		UpdateAutomaticGoalProgress();
	}

	private void LoadNotesFromDb()
	{
		Notes.Clear();
		foreach (NoteItem item in (from n in _dbContext.Notes
			orderby n.CreatedAt descending, n.Id descending
			select n).ToList())
		{
			Notes.Add(item);
		}
		SynchronizeNoteSubscriptions();
		RefreshNoteStatistics();
	}

	public void AddNote(NoteItem note)
	{
		if (note == null)
		{
			return;
		}
		if (note.CreatedAt == default(DateTime))
		{
			note.CreatedAt = DateTime.Now;
		}
		try
		{
			_dbContext.Notes.Add(note);
			_dbContext.SaveChanges();
			if (!Notes.Contains(note))
			{
				Notes.Insert(0, note);
			}
		}
		catch
		{
			try
			{
				_dbContext.Entry(note).State = EntityState.Detached;
			}
			catch
			{
			}
			throw;
		}
	}

	public void UpdateNote(NoteItem note)
	{
		if (note == null)
		{
			return;
		}
		note.UpdatedAt = DateTime.Now;
		NoteItem? tracked = _dbContext.Notes.Local.FirstOrDefault((NoteItem n) => n.Id == note.Id);
		try
		{
			if (tracked != null && !ReferenceEquals(tracked, note))
			{
				tracked.Title = note.Title;
				tracked.Content = note.Content;
				tracked.CreatedAt = note.CreatedAt;
				tracked.UpdatedAt = note.UpdatedAt;
				tracked.IsPinned = note.IsPinned;
			}
			else if (note.Id > 0 && _dbContext.Entry(note).State == EntityState.Detached)
			{
				_dbContext.Notes.Update(note);
			}
			_dbContext.SaveChanges();
			RefreshNoteStatistics();
		}
		catch
		{
			try
			{
				NoteItem target = tracked ?? note;
				var entry = _dbContext.Entry(target);
				if (target.Id > 0 && entry.State == EntityState.Modified)
				{
					entry.Reload();
				}
				else if (target.Id == 0)
				{
					entry.State = EntityState.Detached;
				}
			}
			catch
			{
				try
				{
					_dbContext.Entry(tracked ?? note).State = ((note.Id > 0) ? EntityState.Unchanged : EntityState.Detached);
				}
				catch
				{
				}
			}
			RefreshNoteStatistics();
			throw;
		}
	}

	public void DeleteNote(NoteItem note)
	{
		if (note == null)
		{
			return;
		}
		NoteItem? tracked = _dbContext.Notes.Local.FirstOrDefault((NoteItem n) => n.Id == note.Id);
		try
		{
			if (tracked != null)
			{
				_dbContext.Notes.Remove(tracked);
			}
			else if (note.Id > 0)
			{
				_dbContext.Notes.Remove(note);
			}
			_dbContext.SaveChanges();
			Notes.Remove(note);
			if (tracked != null && !ReferenceEquals(tracked, note))
			{
				Notes.Remove(tracked);
			}
		}
		catch
		{
			try
			{
				NoteItem target = tracked ?? note;
				var entry = _dbContext.Entry(target);
				if (entry.State == EntityState.Deleted)
				{
					entry.State = ((target.Id > 0) ? EntityState.Unchanged : EntityState.Detached);
				}
			}
			catch
			{
				try
				{
					_dbContext.Entry(tracked ?? note).State = EntityState.Detached;
				}
				catch
				{
				}
			}
			throw;
		}
	}

	public void TogglePin(NoteItem note)
	{
		if (note == null)
		{
			return;
		}
		NoteItem target = _dbContext.Notes.Local.FirstOrDefault((NoteItem n) => n.Id == note.Id && note.Id > 0) ?? note;
		bool previousPinned = target.IsPinned;
		try
		{
			target.IsPinned = !previousPinned;
			if (!ReferenceEquals(target, note))
			{
				note.IsPinned = target.IsPinned;
			}
			if (target.Id > 0 && _dbContext.Entry(target).State == EntityState.Detached)
			{
				_dbContext.Notes.Update(target);
			}
			_dbContext.SaveChanges();
			RefreshNoteStatistics();
		}
		catch
		{
			target.IsPinned = previousPinned;
			if (!ReferenceEquals(target, note))
			{
				note.IsPinned = previousPinned;
			}
			try
			{
				var entry = _dbContext.Entry(target);
				if (entry.State == EntityState.Modified)
				{
					entry.State = ((target.Id > 0) ? EntityState.Unchanged : EntityState.Detached);
				}
			}
			catch
			{
				try
				{
					_dbContext.Entry(target).State = ((target.Id > 0) ? EntityState.Unchanged : EntityState.Detached);
				}
				catch
				{
				}
			}
			RefreshNoteStatistics();
			throw;
		}
	}

	private void RefreshSelectedGoalTasks()
	{
		SelectedGoalTasks.Clear();
		if (SelectedGoal == null)
		{
			return;
		}
		foreach (TaskItem item in AllTasks.Where((TaskItem t) => t.GoalId == SelectedGoal.Id))
		{
			SelectedGoalTasks.Add(item);
		}
	}

	public void UpdateAutomaticGoalProgress()
	{
		if (_isUpdatingAutomaticGoalProgress)
		{
			return;
		}

		_isUpdatingAutomaticGoalProgress = true;
		try
		{
			List<GoalItem> changedGoals = new List<GoalItem>();

			foreach (GoalItem g in Goals)
			{
				if (g.ProgressMode != GoalProgressMode.Automatic)
				{
					continue;
				}
				List<TaskItem> list = AllTasks.Where((TaskItem t) => t.GoalId == g.Id).ToList();
				double num = Enumerable.Count(list, (TaskItem t) => t.IsCompleted);
				ICollection<MilestoneItem> collection = g.Milestones ?? new List<MilestoneItem>();
				double num2 = 0.0;
				int count = collection.Count;
				foreach (MilestoneItem item in collection)
				{
					num2 += (double)item.ProgressPercentage / 100.0;
				}
				double num3 = list.Count + count;
				double a = ((num3 == 0.0) ? 0.0 : ((num + num2) / num3 * 100.0));
				int newProgress = (int)Math.Round(a);
				if (g.Progress != newProgress)
				{
					g.Progress = newProgress;
					if (g.Id > 0)
					{
						changedGoals.Add(g);
					}
				}
			}

			if (changedGoals.Count > 0)
			{
				PersistAutomaticGoalProgress(changedGoals);
			}
		}
		finally
		{
			_isUpdatingAutomaticGoalProgress = false;
		}
	}

	private void PersistAutomaticGoalProgress(List<GoalItem> changedGoals)
	{
		try
		{
			using var db = new AppDbContext();
			foreach (var goal in changedGoals)
			{
				db.Database.ExecuteSqlRaw(
					"UPDATE Goals SET Progress = {0} WHERE Id = {1};",
					goal.Progress,
					goal.Id);
			}
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"Failed to persist automatic goal progress: {ex.Message}");
		}

		try
		{
			foreach (var goal in changedGoals)
			{
				var entry = _dbContext.Entry(goal);
				if (entry.State != EntityState.Detached)
				{
					entry.Property(x => x.Progress).CurrentValue = goal.Progress;
					entry.Property(x => x.Progress).OriginalValue = goal.Progress;
					entry.Property(x => x.Progress).IsModified = false;
				}
			}
		}
		catch
		{
		}
	}

	public void DetachGoalGraph(GoalItem goal)
	{
		try
		{
			if (goal.Milestones != null)
			{
				foreach (var m in goal.Milestones)
				{
					if (m.ChecklistItems != null)
					{
						foreach (var c in m.ChecklistItems)
						{
							var cEntry = _dbContext.Entry(c);
							if (cEntry.State != EntityState.Detached)
							{
								cEntry.State = EntityState.Detached;
							}
						}
					}
					var mEntry = _dbContext.Entry(m);
					if (mEntry.State != EntityState.Detached)
					{
						mEntry.State = EntityState.Detached;
					}
				}
			}
			var gEntry = _dbContext.Entry(goal);
			if (gEntry.State != EntityState.Detached)
			{
				gEntry.State = EntityState.Detached;
			}
		}
		catch
		{
		}
	}

	public void DetachTask(TaskItem task)
	{
		try
		{
			var entry = _dbContext.Entry(task);
			if (entry.State != EntityState.Detached)
			{
				entry.State = EntityState.Detached;
			}
		}
		catch
		{
		}
	}

	private bool MatchesTaskFilter(TaskItem task)
	{
		if (TaskStatusFilter == "Active" && task.IsCompleted)
		{
			return false;
		}
		if (TaskStatusFilter == "Completed" && !task.IsCompleted)
		{
			return false;
		}
		if (!string.IsNullOrWhiteSpace(TaskSearchText))
		{
			string query = TaskSearchText.Trim();
			bool matchTitle = !string.IsNullOrEmpty(task.Title) && task.Title.Contains(query, StringComparison.OrdinalIgnoreCase);
			bool matchDesc = !string.IsNullOrEmpty(task.Description) && task.Description.Contains(query, StringComparison.OrdinalIgnoreCase);
			if (!matchTitle && !matchDesc)
			{
				return false;
			}
		}
		return true;
	}

	public void RefreshWeeklyPlanner()
	{
		WeeklySummaries.Clear();
		DateTime selectedWeekStart = SelectedWeekStart;
		WeekColumns.Clear();
		for (int i = 0; i < 7; i++)
		{
			DateTime date = selectedWeekStart.AddDays(i);
			List<TaskItem> list = AllTasks.Where((TaskItem t) => t.DueDate.HasValue && t.DueDate.Value.Date == date).ToList();
			WeeklySummaries.Add(new DaySummary
			{
				Date = date,
				TaskCount = list.Count,
				CompletedCount = Enumerable.Count(list, (TaskItem t) => t.IsCompleted)
			});
			DayColumn dayColumn = new DayColumn
			{
				Date = date,
				IsToday = (date.Date == DateTime.Today),
				IsSelected = (date.Date == SelectedDate),
				IsLast = (i == 6)
			};
			foreach (TaskItem item in list.Where(MatchesTaskFilter))
			{
				dayColumn.Tasks.Add(item);
			}
			WeekColumns.Add(dayColumn);
		}
		SelectedDayTasks.Clear();
		foreach (TaskItem item2 in AllTasks.Where((TaskItem t) => t.DueDate.HasValue && t.DueDate.Value.Date == SelectedDate).Where(MatchesTaskFilter))
		{
			SelectedDayTasks.Add(item2);
		}
		OnPropertyChanged("WeeklyTotalTasks");
		OnPropertyChanged("WeeklyCompletedTasks");
		OnPropertyChanged("WeeklyCompletionPercentage");
		OnPropertyChanged("CurrentWeekStart");
	}

	private void RefreshAllGroupsAndStatistics()
	{
		OverdueTasks.Clear();
		foreach (TaskItem item in AllTasks.Where(IsOverdue))
		{
			OverdueTasks.Add(item);
		}
		TodayTasks.Clear();
		foreach (TaskItem item2 in AllTasks.Where(IsToday))
		{
			TodayTasks.Add(item2);
		}
		ThisWeekTasks.Clear();
		foreach (TaskItem item3 in AllTasks.Where(IsThisWeek))
		{
			ThisWeekTasks.Add(item3);
		}
		LaterTasks.Clear();
		foreach (TaskItem item4 in AllTasks.Where(IsLater))
		{
			LaterTasks.Add(item4);
		}
		Top3Tasks.Clear();
		List<TaskItem> first = (from t in OverdueTasks
			where !t.IsCompleted
			orderby (t.Priority != TaskPriority.High) ? ((t.Priority == TaskPriority.Medium) ? 1 : 2) : 0, t.DueDate ?? DateTime.MaxValue
			select t).ToList();
		IEnumerable<TaskItem> second = TodayTasks.Where((TaskItem t) => !t.IsCompleted && t.Priority == TaskPriority.High);
		IEnumerable<TaskItem> second2 = TodayTasks.Where((TaskItem t) => !t.IsCompleted && t.Priority == TaskPriority.Medium);
		IEnumerable<TaskItem> second3 = TodayTasks.Where((TaskItem t) => !t.IsCompleted && t.Priority == TaskPriority.Low);
		IEnumerable<TaskItem> second4 = TodayTasks.Where((TaskItem t) => t.IsCompleted);
		IEnumerable<TaskItem> enumerable = first.Concat(second).Concat(second2).Concat(second3)
			.Concat(second4)
			.Distinct()
			.Take(3);
		foreach (TaskItem item5 in enumerable)
		{
			Top3Tasks.Add(item5);
		}
		OnPropertyChanged("OverdueTasksCount");
		OnPropertyChanged("TodayTasksCount");
		OnPropertyChanged("ThisWeekTasksCount");
		OnPropertyChanged("LaterTasksCount");
		OnPropertyChanged("TotalTasks");
		OnPropertyChanged("CompletedTasksCount");
		OnPropertyChanged("CompletionPercentage");
		UpdateTodayActivityScore();
	}

	private void Goals_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		SynchronizeGoalSubscriptions();
		RefreshGoalStatistics();
	}

	private void SynchronizeGoalSubscriptions()
	{
		HashSet<GoalItem> hashSet = new HashSet<GoalItem>(Goals);
		foreach (GoalItem item in _subscribedGoals.ToList())
		{
			if (!hashSet.Contains(item))
			{
				item.PropertyChanged -= Goal_PropertyChanged;
				_subscribedGoals.Remove(item);
			}
		}
		foreach (GoalItem item2 in hashSet)
		{
			if (_subscribedGoals.Add(item2))
			{
				item2.PropertyChanged += Goal_PropertyChanged;
			}
		}
	}

	private void Goal_PropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		RefreshGoalStatistics();
		if (e.PropertyName == "Milestones" || e.PropertyName == "MilestoneProgress" || e.PropertyName == "ProgressMode")
		{
			UpdateAutomaticGoalProgress();
		}
	}

	private void RefreshGoalStatistics()
	{
		OnPropertyChanged("TotalGoals");
		OnPropertyChanged("GoalsCount");
		OnPropertyChanged("ActiveGoalsCount");
		OnPropertyChanged("CompletedGoalsCount");
		OnPropertyChanged("AverageGoalProgress");
		Top3Goals.Clear();
		foreach (GoalItem item in Goals.Take(3))
		{
			Top3Goals.Add(item);
		}
		UpdateTodayActivityScore();
	}

	private void SyncMilestoneAfterServiceUpdate(MilestoneItem milestoneItem, int newValue)
	{
		milestoneItem.CurrentValue = newValue;
		var entry = _dbContext.Entry(milestoneItem);
		if (entry.State != EntityState.Detached)
		{
			entry.OriginalValues.SetValues(entry.CurrentValues);
			entry.State = EntityState.Unchanged;
		}
	}

	private void SyncChecklistCompletionAfterServiceUpdate(MilestoneItem milestoneItem, bool isCompleted)
	{
		milestoneItem.IsCompleted = isCompleted;
		var entry = _dbContext.Entry(milestoneItem);
		if (entry.State != EntityState.Detached)
		{
			entry.OriginalValues.SetValues(entry.CurrentValues);
			entry.State = EntityState.Unchanged;
		}
	}

	private void LoadHabitsFromDb()
	{
		AppDbContext.EnsureHabitsSchema(_dbContext);
		Habits.Clear();
		List<HabitItem> habits = _dbContext.Habits.OrderBy((HabitItem h) => h.Id).ToList();
		RefreshAllHabitsWeeklyProgress(habits, persistSummaryChanges: true);
		foreach (HabitItem item in habits)
		{
			Habits.Add(item);
		}
		SynchronizeHabitSubscriptions();
		RefreshHabitStatistics();
	}

	private void RefreshAllHabitsWeeklyProgress(IEnumerable<HabitItem>? targetHabits = null, bool persistSummaryChanges = false)
	{
		List<HabitItem> habitList = (targetHabits ?? Habits).ToList();
		DateTime weekStart = DateTime.SpecifyKind(CurrentWeekStart.Date, DateTimeKind.Unspecified);
		DateTime nextWeekStart = DateTime.SpecifyKind(NextWeekStart.Date, DateTimeKind.Unspecified);
		DateTime today = DateTime.SpecifyKind(CurrentDate.Date, DateTimeKind.Unspecified);
		bool prevGuard = _isUpdatingHabitProgress;
		_isUpdatingHabitProgress = true;
		try
		{
			List<DailyProgressItem> weekEntries = _dbContext.DailyProgresses
				.Where((DailyProgressItem d) => d.Date >= weekStart && d.Date < nextWeekStart)
				.ToList();
			foreach (HabitItem habit in habitList)
			{
				ObservableCollection<DailyProgressItem> weekProgress = new ObservableCollection<DailyProgressItem>();
				for (int i = 0; i < 7; i++)
				{
					DateTime dayDate = DateTime.SpecifyKind(weekStart.AddDays(i).Date, DateTimeKind.Unspecified);
					DailyProgressItem? existing = _dbContext.DailyProgresses.Local
						.FirstOrDefault((DailyProgressItem d) => d.HabitItemId == habit.Id && habit.Id > 0 && d.Date.Date == dayDate)
						?? weekEntries.FirstOrDefault((DailyProgressItem d) => d.HabitItemId == habit.Id && habit.Id > 0 && d.Date.Date == dayDate);
					if (existing != null)
					{
						existing.Date = dayDate;
						existing.IsToday = dayDate == today;
						weekProgress.Add(existing);
					}
					else
					{
						DailyProgressItem newSlot = new DailyProgressItem
						{
							HabitItemId = habit.Id,
							Date = dayDate,
							IsToday = dayDate == today,
							IsCompleted = false
						};
						if (dayDate == today && habit.Id > 0)
						{
							_dbContext.DailyProgresses.Add(newSlot);
						}
						weekProgress.Add(newSlot);
					}
				}
				habit.WeeklyProgress = weekProgress;
			}
			if (persistSummaryChanges && _dbContext.ChangeTracker.HasChanges())
			{
				try
				{
					_dbContext.SaveChanges();
				}
				catch
				{
				}
			}
		}
		finally
		{
			_isUpdatingHabitProgress = prevGuard;
		}
		SynchronizeHabitSubscriptions();
	}

	public void AddHabit(HabitItem habit)
	{
		if (habit == null)
		{
			return;
		}
		if (habit.TargetThisWeek <= 0)
		{
			habit.TargetThisWeek = 7;
		}
		try
		{
			_dbContext.Habits.Add(habit);
			_dbContext.SaveChanges();
			RefreshAllHabitsWeeklyProgress(new HabitItem[] { habit }, persistSummaryChanges: true);
			if (!Habits.Contains(habit))
			{
				Habits.Add(habit);
			}
			SynchronizeHabitSubscriptions();
			RefreshHabitStatistics();
		}
		catch
		{
			try
			{
				_dbContext.Entry(habit).State = EntityState.Detached;
				habit.Id = 0;
			}
			catch
			{
			}
			throw;
		}
	}

	public void UpdateHabit(HabitItem habit)
	{
		if (habit == null)
		{
			return;
		}
		HabitItem? tracked = _dbContext.Habits.Local.FirstOrDefault((HabitItem h) => h.Id == habit.Id && habit.Id > 0);
		try
		{
			if (tracked != null && !ReferenceEquals(tracked, habit))
			{
				tracked.Title = habit.Title;
				tracked.TargetThisWeek = habit.TargetThisWeek;
				tracked.CompletedThisWeek = habit.CompletedThisWeek;
				tracked.IsCompletedToday = habit.IsCompletedToday;
			}
			else if (habit.Id > 0 && _dbContext.Entry(habit).State == EntityState.Detached)
			{
				_dbContext.Habits.Update(habit);
			}
			_dbContext.SaveChanges();
			RefreshHabitStatistics();
		}
		catch
		{
			try
			{
				HabitItem target = tracked ?? habit;
				var entry = _dbContext.Entry(target);
				if (target.Id > 0 && entry.State == EntityState.Modified)
				{
					entry.Reload();
				}
				else if (target.Id == 0)
				{
					entry.State = EntityState.Detached;
				}
			}
			catch
			{
				try
				{
					_dbContext.Entry(tracked ?? habit).State = ((habit.Id > 0) ? EntityState.Unchanged : EntityState.Detached);
				}
				catch
				{
				}
			}
			RefreshHabitStatistics();
			throw;
		}
	}

	public void DeleteHabit(HabitItem habit)
	{
		if (habit == null)
		{
			return;
		}
		HabitItem? tracked = _dbContext.Habits.Local.FirstOrDefault((HabitItem h) => h.Id == habit.Id && habit.Id > 0);
		try
		{
			if (tracked != null)
			{
				_dbContext.Habits.Remove(tracked);
			}
			else if (habit.Id > 0)
			{
				_dbContext.Habits.Remove(habit);
			}
			_dbContext.SaveChanges();
			Habits.Remove(habit);
			if (tracked != null && !ReferenceEquals(tracked, habit))
			{
				Habits.Remove(tracked);
			}
		}
		catch
		{
			try
			{
				HabitItem target = tracked ?? habit;
				var entry = _dbContext.Entry(target);
				if (entry.State == EntityState.Deleted)
				{
					entry.State = ((target.Id > 0) ? EntityState.Unchanged : EntityState.Detached);
				}
				foreach (DailyProgressItem dp in _dbContext.DailyProgresses.Local.Where((DailyProgressItem d) => d.HabitItemId == target.Id).ToList())
				{
					var dpEntry = _dbContext.Entry(dp);
					if (dpEntry.State == EntityState.Deleted)
					{
						dpEntry.State = ((dp.Id > 0) ? EntityState.Unchanged : EntityState.Detached);
					}
				}
			}
			catch
			{
				try
				{
					_dbContext.Entry(tracked ?? habit).State = EntityState.Detached;
				}
				catch
				{
				}
			}
			throw;
		}
	}

	public void ToggleHabitDay(HabitItem habit, DateTime? date = null)
	{
		if (habit == null)
		{
			return;
		}
		DateTime targetDate = DateTime.SpecifyKind((date ?? CurrentDate).Date, DateTimeKind.Unspecified);
		DailyProgressItem? weekSlot = habit.WeeklyProgress.FirstOrDefault((DailyProgressItem d) => d.Date.Date == targetDate);
		if (weekSlot != null)
		{
			weekSlot.IsCompleted = !weekSlot.IsCompleted;
			return;
		}
		if (habit.Id <= 0)
		{
			return;
		}
		DailyProgressItem? existing = _dbContext.DailyProgresses.Local
			.FirstOrDefault((DailyProgressItem d) => d.HabitItemId == habit.Id && d.Date.Date == targetDate)
			?? _dbContext.DailyProgresses.FirstOrDefault((DailyProgressItem d) => d.HabitItemId == habit.Id && d.Date == targetDate);
		bool previousCompleted = existing?.IsCompleted ?? false;
		DailyProgressItem targetItem = existing ?? new DailyProgressItem
		{
			HabitItemId = habit.Id,
			Date = targetDate,
			IsToday = targetDate == CurrentDate.Date,
			IsCompleted = false
		};
		bool prevGuard = _isUpdatingHabitProgress;
		_isUpdatingHabitProgress = true;
		try
		{
			targetItem.IsCompleted = !previousCompleted;
			targetItem.IsToday = targetDate == CurrentDate.Date;
			if (existing == null)
			{
				_dbContext.DailyProgresses.Add(targetItem);
			}
			else if (_dbContext.Entry(targetItem).State == EntityState.Detached)
			{
				_dbContext.DailyProgresses.Update(targetItem);
			}
			_dbContext.SaveChanges();
			RefreshHabitStatistics();
		}
		catch
		{
			targetItem.IsCompleted = previousCompleted;
			try
			{
				var entry = _dbContext.Entry(targetItem);
				if (existing == null || targetItem.Id == 0 || entry.State == EntityState.Added)
				{
					entry.State = EntityState.Detached;
					targetItem.Id = 0;
				}
				else if (entry.State == EntityState.Modified)
				{
					entry.Reload();
				}
			}
			catch
			{
			}
			RefreshHabitStatistics();
			throw;
		}
		finally
		{
			_isUpdatingHabitProgress = prevGuard;
		}
	}

	private void PersistDailyProgressChange(DailyProgressItem item)
	{
		HabitItem? habit = Habits.FirstOrDefault((HabitItem h) => (item.HabitItemId > 0 && h.Id == item.HabitItemId) || h.WeeklyProgress.Contains(item));
		if (habit == null || habit.Id <= 0)
		{
			RefreshHabitStatistics();
			return;
		}
		DateTime dayDate = DateTime.SpecifyKind(item.Date.Date, DateTimeKind.Unspecified);
		bool desiredCompleted = item.IsCompleted;
		bool previousCompleted = !desiredCompleted;
		DailyProgressItem? existing = _dbContext.DailyProgresses.Local
			.FirstOrDefault((DailyProgressItem d) => d.HabitItemId == habit.Id && d.Date.Date == dayDate)
			?? _dbContext.DailyProgresses.FirstOrDefault((DailyProgressItem d) => d.HabitItemId == habit.Id && d.Date == dayDate);
		DailyProgressItem targetRecord = existing ?? item;
		bool wasAdded = false;
		bool prevGuard = _isUpdatingHabitProgress;
		_isUpdatingHabitProgress = true;
		try
		{
			item.HabitItemId = habit.Id;
			item.Date = dayDate;
			item.IsToday = dayDate == CurrentDate.Date;
			if (existing == null)
			{
				wasAdded = true;
				_dbContext.DailyProgresses.Add(item);
			}
			else if (!ReferenceEquals(existing, item))
			{
				existing.Date = dayDate;
				existing.IsToday = item.IsToday;
				existing.IsCompleted = desiredCompleted;
			}
			else if (_dbContext.Entry(item).State == EntityState.Detached)
			{
				_dbContext.DailyProgresses.Update(item);
			}
			habit.CompletedThisWeek = habit.WeeklyProgress.Count((DailyProgressItem d) => d.IsCompleted);
			habit.IsCompletedToday = habit.WeeklyProgress.FirstOrDefault((DailyProgressItem d) => d.IsToday)?.IsCompleted ?? false;
			_dbContext.SaveChanges();
			if (!ReferenceEquals(targetRecord, item))
			{
				item.Id = targetRecord.Id;
			}
			RefreshHabitStatistics();
		}
		catch
		{
			item.IsCompleted = previousCompleted;
			if (!ReferenceEquals(targetRecord, item))
			{
				targetRecord.IsCompleted = previousCompleted;
			}
			habit.CompletedThisWeek = habit.WeeklyProgress.Count((DailyProgressItem d) => d.IsCompleted);
			habit.IsCompletedToday = habit.WeeklyProgress.FirstOrDefault((DailyProgressItem d) => d.IsToday)?.IsCompleted ?? false;
			try
			{
				var entry = _dbContext.Entry(targetRecord);
				if (wasAdded || targetRecord.Id == 0 || entry.State == EntityState.Added)
				{
					entry.State = EntityState.Detached;
					targetRecord.Id = 0;
				}
				else if (entry.State == EntityState.Modified)
				{
					entry.Reload();
				}
			}
			catch
			{
				try
				{
					_dbContext.Entry(targetRecord).State = ((targetRecord.Id > 0) ? EntityState.Unchanged : EntityState.Detached);
				}
				catch
				{
				}
			}
			try
			{
				var habitEntry = _dbContext.Entry(habit);
				if (habit.Id > 0 && habitEntry.State == EntityState.Modified)
				{
					habitEntry.Reload();
					habit.CompletedThisWeek = habit.WeeklyProgress.Count((DailyProgressItem d) => d.IsCompleted);
					habit.IsCompletedToday = habit.WeeklyProgress.FirstOrDefault((DailyProgressItem d) => d.IsToday)?.IsCompleted ?? false;
				}
			}
			catch
			{
			}
			RefreshHabitStatistics();
			throw;
		}
		finally
		{
			_isUpdatingHabitProgress = prevGuard;
		}
	}

	private void DailyProgressItem_PropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (_isUpdatingHabitProgress)
		{
			return;
		}
		if (e.PropertyName == "IsCompleted" && sender is DailyProgressItem item)
		{
			PersistDailyProgressChange(item);
		}
	}

	private void Habits_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		SynchronizeHabitSubscriptions();
		RefreshHabitStatistics();
	}

	private void SynchronizeHabitSubscriptions()
	{
		HashSet<HabitItem> hashSet = new HashSet<HabitItem>(Habits);
		foreach (HabitItem item in _subscribedHabits.ToList())
		{
			if (!hashSet.Contains(item))
			{
				item.PropertyChanged -= Habit_PropertyChanged;
				_subscribedHabits.Remove(item);
			}
		}
		foreach (HabitItem item2 in hashSet)
		{
			if (_subscribedHabits.Add(item2))
			{
				item2.PropertyChanged += Habit_PropertyChanged;
			}
		}
		HashSet<DailyProgressItem> dailySet = new HashSet<DailyProgressItem>(Habits.SelectMany((HabitItem h) => h.WeeklyProgress));
		foreach (DailyProgressItem dp in _subscribedDailyProgressItems.ToList())
		{
			if (!dailySet.Contains(dp))
			{
				dp.PropertyChanged -= DailyProgressItem_PropertyChanged;
				_subscribedDailyProgressItems.Remove(dp);
			}
		}
		foreach (DailyProgressItem dp2 in dailySet)
		{
			if (_subscribedDailyProgressItems.Add(dp2))
			{
				dp2.PropertyChanged += DailyProgressItem_PropertyChanged;
			}
		}
	}

	private void Habit_PropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName == "CurrentStreak" || e.PropertyName == "LongestStreak" || e.PropertyName == "StreakSummaryText")
		{
			return;
		}
		if (e.PropertyName == "WeeklyProgress")
		{
			SynchronizeHabitSubscriptions();
		}
		RefreshHabitStatistics();
	}

	private void RefreshHabitStatistics()
	{
		if (_isRefreshingHabitStatistics)
		{
			return;
		}
		_isRefreshingHabitStatistics = true;
		try
		{
			RefreshHabitStreaks();
			OnPropertyChanged("TotalHabits");
			OnPropertyChanged("HabitsCount");
			OnPropertyChanged("HabitsCompletedTodayCount");
			OnPropertyChanged("TotalHabitsCompletedThisWeek");
			OnPropertyChanged("TotalHabitsTargetThisWeek");
			OnPropertyChanged("HabitsTodayCompletionPercentage");
			OnPropertyChanged("HabitsWeeklyCompletionPercentage");
			OnPropertyChanged("CurrentHabitStreak");
			OnPropertyChanged("LongestHabitStreak");
			OnPropertyChanged("HabitsStreakSummaryDisplay");
			RefreshHabitHeatmap();
			UpdateTodayActivityScore();
		}
		finally
		{
			_isRefreshingHabitStatistics = false;
		}
	}

	public void RefreshHabitStreaks()
	{
		DateTime today = DateTime.SpecifyKind(CurrentDate.Date, DateTimeKind.Unspecified);
		DateTime nextDay = today.AddDays(1);

		List<DailyProgressItem> persistedCompleted;
		try
		{
			persistedCompleted = _dbContext.DailyProgresses
				.Where((DailyProgressItem d) => d.Date < nextDay && d.IsCompleted)
				.ToList();
		}
		catch
		{
			persistedCompleted = new List<DailyProgressItem>();
		}

		List<DailyProgressItem> localEntries = _dbContext.DailyProgresses.Local
			.Where((DailyProgressItem d) => d.Date < nextDay)
			.ToList();

		foreach (HabitItem habit in Habits)
		{
			HashSet<DateTime> completedDates = new HashSet<DateTime>();
			if (habit.Id > 0)
			{
				foreach (DailyProgressItem item in persistedCompleted.Where((DailyProgressItem d) => d.HabitItemId == habit.Id))
				{
					completedDates.Add(item.Date.Date);
				}
				foreach (DailyProgressItem localItem in localEntries.Where((DailyProgressItem d) => d.HabitItemId == habit.Id))
				{
					if (localItem.IsCompleted)
					{
						completedDates.Add(localItem.Date.Date);
					}
					else
					{
						completedDates.Remove(localItem.Date.Date);
					}
				}
			}
			foreach (DailyProgressItem slot in habit.WeeklyProgress)
			{
				if (slot.Date.Date <= today)
				{
					if (slot.IsCompleted)
					{
						completedDates.Add(slot.Date.Date);
					}
					else
					{
						completedDates.Remove(slot.Date.Date);
					}
				}
			}

			(int currentStreak, int longestStreak) = CalculateHabitStreaks(habit, completedDates, today);
			habit.CurrentStreak = currentStreak;
			habit.LongestStreak = longestStreak;
		}
	}

	private (int CurrentStreak, int LongestStreak) CalculateHabitStreaks(HabitItem habit, HashSet<DateTime> completedDates, DateTime today)
	{
		DateTime normalizedToday = today.Date;
		List<DateTime> sortedDates = completedDates
			.Where((DateTime d) => d.Date <= normalizedToday)
			.Select((DateTime d) => d.Date)
			.Distinct()
			.OrderBy((DateTime d) => d)
			.ToList();

		if (sortedDates.Count == 0)
		{
			return (0, 0);
		}

		int target = Math.Clamp((habit.TargetThisWeek > 0) ? habit.TargetThisWeek : 7, 1, 7);

		if (target >= 7)
		{
			int currentDailyStreak = 0;
			DateTime cursor = completedDates.Contains(normalizedToday) ? normalizedToday : normalizedToday.AddDays(-1);
			while (completedDates.Contains(cursor))
			{
				currentDailyStreak++;
				cursor = cursor.AddDays(-1);
			}

			int longestDailyStreak = 0;
			int run = 0;
			DateTime? prev = null;
			foreach (DateTime d in sortedDates)
			{
				run = ((prev.HasValue && d == prev.Value.AddDays(1)) ? (run + 1) : 1);
				if (run > longestDailyStreak)
				{
					longestDailyStreak = run;
				}
				prev = d;
			}

			return (currentDailyStreak, Math.Max(longestDailyStreak, currentDailyStreak));
		}

		Dictionary<DateTime, int> completionsByWeek = new Dictionary<DateTime, int>();
		foreach (DateTime d in sortedDates)
		{
			DateTime wk = _dateTimeService.GetWeekStart(d).Date;
			completionsByWeek[wk] = (completionsByWeek.TryGetValue(wk, out int existingCount) ? (existingCount + 1) : 1);
		}

		DateTime currentWeekStart = _dateTimeService.GetWeekStart(normalizedToday).Date;
		int currentWeekCompletions = (completionsByWeek.TryGetValue(currentWeekStart, out int cwc) ? cwc : 0);
		int daysElapsedBeforeToday = Math.Clamp((normalizedToday - currentWeekStart).Days, 0, 7);
		int completedBeforeToday = sortedDates.Count((DateTime d) => d >= currentWeekStart && d < normalizedToday);
		int missedBeforeToday = daysElapsedBeforeToday - completedBeforeToday;
		int allowedMissesPerWeek = 7 - target;
		bool currentWeekOnTrack = (currentWeekCompletions >= target) || (missedBeforeToday <= allowedMissesPerWeek);

		int currentStreak = 0;
		if (currentWeekOnTrack)
		{
			currentStreak = currentWeekCompletions;
			DateTime weekCursor = currentWeekStart.AddDays(-7);
			while (completionsByWeek.TryGetValue(weekCursor, out int pastWeekCompletions) && pastWeekCompletions >= target)
			{
				currentStreak += pastWeekCompletions;
				weekCursor = weekCursor.AddDays(-7);
			}
		}
		else
		{
			DateTime tailCursor = completedDates.Contains(normalizedToday) ? normalizedToday : normalizedToday.AddDays(-1);
			while (tailCursor >= currentWeekStart && completedDates.Contains(tailCursor))
			{
				currentStreak++;
				tailCursor = tailCursor.AddDays(-1);
			}
		}

		int longestStreak = 0;
		int activeChainCompletions = 0;
		DateTime firstWeek = _dateTimeService.GetWeekStart(sortedDates[0]).Date;
		for (DateTime w = firstWeek; w <= currentWeekStart; w = w.AddDays(7))
		{
			int wc = (completionsByWeek.TryGetValue(w, out int count) ? count : 0);
			if (w == currentWeekStart)
			{
				if (currentWeekOnTrack)
				{
					activeChainCompletions += wc;
					if (activeChainCompletions > longestStreak)
					{
						longestStreak = activeChainCompletions;
					}
				}
				else
				{
					if (wc > longestStreak)
					{
						longestStreak = wc;
					}
					activeChainCompletions = 0;
				}
			}
			else if (wc >= target)
			{
				activeChainCompletions += wc;
				if (activeChainCompletions > longestStreak)
				{
					longestStreak = activeChainCompletions;
				}
			}
			else
			{
				if (wc > longestStreak)
				{
					longestStreak = wc;
				}
				activeChainCompletions = 0;
			}
		}

		return (currentStreak, Math.Max(longestStreak, currentStreak));
	}

	private void RefreshHabitHeatmap()
	{
		DateTime today = DateTime.SpecifyKind(CurrentDate.Date, DateTimeKind.Unspecified);
		DateTime startDate = today.AddDays(-29);
		DateTime nextDay = today.AddDays(1);

		List<DailyProgressItem> entries;
		try
		{
			entries = _dbContext.DailyProgresses
				.Where((DailyProgressItem d) => d.Date >= startDate && d.Date < nextDay && d.IsCompleted)
				.ToList();
		}
		catch
		{
			entries = new List<DailyProgressItem>();
		}

		List<DailyProgressItem> localCompleted = _dbContext.DailyProgresses.Local
			.Where((DailyProgressItem d) => d.Date >= startDate && d.Date < nextDay && d.IsCompleted)
			.ToList();

		for (int i = 0; i < 30; i++)
		{
			DateTime dayDate = startDate.AddDays(i);
			int completedCount = entries.Count((DailyProgressItem e) => e.Date.Date == dayDate)
				+ localCompleted.Count((DailyProgressItem l) => l.Date.Date == dayDate && !entries.Contains(l));
			bool isToday = (dayDate == today);
			int level = (completedCount == 0) ? 0 : (completedCount >= 3 ? 3 : (completedCount == 2 ? 2 : 1));

			if (i < Past30DaysHeatmap.Count)
			{
				HabitHeatmapDay item = Past30DaysHeatmap[i];
				item.Date = dayDate;
				item.DayNumber = dayDate.Day.ToString();
				item.CompletedCount = completedCount;
				item.IsToday = isToday;
				item.IntensityLevel = level;
			}
			else
			{
				Past30DaysHeatmap.Add(new HabitHeatmapDay
				{
					Date = dayDate,
					DayNumber = dayDate.Day.ToString(),
					CompletedCount = completedCount,
					IsToday = isToday,
					IntensityLevel = level
				});
			}
		}

		while (Past30DaysHeatmap.Count > 30)
		{
			Past30DaysHeatmap.RemoveAt(Past30DaysHeatmap.Count - 1);
		}

		if (_selectedHeatmapDate != default(DateTime))
		{
			LoadHeatmapDayDetails(_selectedHeatmapDate);
		}
	}

	public void LoadHeatmapDayDetails(DateTime date)
	{
		DateTime targetDate = DateTime.SpecifyKind(date.Date, DateTimeKind.Unspecified);
		DateTime today = DateTime.SpecifyKind(CurrentDate.Date, DateTimeKind.Unspecified);
		DateTime nextTargetDay = targetDate.AddDays(1);
		_selectedHeatmapDate = targetDate;

		SelectedDayCompletedHabits.Clear();
		SelectedDayIncompleteHabits.Clear();

		List<DailyProgressItem> persistedUpToDate;
		try
		{
			persistedUpToDate = _dbContext.DailyProgresses
				.Where((DailyProgressItem d) => d.Date < nextTargetDay)
				.ToList();
		}
		catch
		{
			persistedUpToDate = new List<DailyProgressItem>();
		}

		List<DailyProgressItem> localTrackedUpToDate = _dbContext.DailyProgresses.Local
			.Where((DailyProgressItem d) => d.Date < nextTargetDay && (_dbContext.Entry(d).State != EntityState.Detached))
			.ToList();

		foreach (HabitItem habit in Habits)
		{
			bool existedOnTargetDate = (targetDate == today)
				|| persistedUpToDate.Any((DailyProgressItem d) => d.HabitItemId == habit.Id && d.Date.Date <= targetDate)
				|| localTrackedUpToDate.Any((DailyProgressItem d) => d.HabitItemId == habit.Id && d.Date.Date <= targetDate);

			if (!existedOnTargetDate)
			{
				continue;
			}

			DailyProgressItem? dayRecord = localTrackedUpToDate
				.FirstOrDefault((DailyProgressItem d) => d.HabitItemId == habit.Id && d.Date.Date == targetDate)
				?? persistedUpToDate.FirstOrDefault((DailyProgressItem d) => d.HabitItemId == habit.Id && d.Date.Date == targetDate);

			bool isCompleted = dayRecord?.IsCompleted ?? ((targetDate == today) && habit.IsCompletedToday);
			HabitDayDetailItem detailItem = new HabitDayDetailItem
			{
				Title = habit.Title,
				IsCompleted = isCompleted
			};

			if (isCompleted)
			{
				SelectedDayCompletedHabits.Add(detailItem);
			}
			else
			{
				SelectedDayIncompleteHabits.Add(detailItem);
			}
		}

		OnPropertyChanged("SelectedHeatmapDate");
		OnPropertyChanged("SelectedHeatmapDateDisplay");
		OnPropertyChanged("SelectedDayCompletedCount");
		OnPropertyChanged("SelectedDayIncompleteCount");
		OnPropertyChanged("SelectedDayTotalCount");
		OnPropertyChanged("SelectedDayCompletionPercentage");
		OnPropertyChanged("SelectedDayHasRecordedHabits");
	}

	private void Notes_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		SynchronizeNoteSubscriptions();
		RefreshNoteStatistics();
	}

	private void SynchronizeNoteSubscriptions()
	{
		HashSet<NoteItem> hashSet = new HashSet<NoteItem>(Notes);
		foreach (NoteItem item in _subscribedNotes.ToList())
		{
			if (!hashSet.Contains(item))
			{
				item.PropertyChanged -= Note_PropertyChanged;
				_subscribedNotes.Remove(item);
			}
		}
		foreach (NoteItem item2 in hashSet)
		{
			if (_subscribedNotes.Add(item2))
			{
				item2.PropertyChanged += Note_PropertyChanged;
			}
		}
	}

	private void Note_PropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		RefreshNoteStatistics();
	}

	private void RefreshNoteStatistics()
	{
		OnPropertyChanged("TotalNotes");
		OnPropertyChanged("NotesCount");
		OnPropertyChanged("PinnedNotesCount");
		OnPropertyChanged("ThisWeekNotesCount");
		OnPropertyChanged("RecentNotesCount");
		OnPropertyChanged("PinnedNotes");
		OnPropertyChanged("ThisWeekNotes");
		OnPropertyChanged("RecentNotes");
	}

	private void UpdateTodayActivityScore()
	{
		DateTime today = DateTime.SpecifyKind(CurrentDate.Date, DateTimeKind.Unspecified);
		DateTime startDate = DateTime.SpecifyKind(today.AddDays(-6.0), DateTimeKind.Unspecified);
		DateTime endDateExclusive = DateTime.SpecifyKind(today.AddDays(1.0), DateTimeKind.Unspecified);

		Dictionary<DateTime, int> dailyCounts = new Dictionary<DateTime, int>();
		for (int i = 0; i < 7; i++)
		{
			dailyCounts[startDate.AddDays(i)] = 0;
		}

		try
		{
			var completedHabitDays = _dbContext.DailyProgresses
				.AsNoTracking()
				.Where((DailyProgressItem d) => d.IsCompleted && d.Date >= startDate && d.Date < endDateExclusive)
				.Select((DailyProgressItem d) => new { d.HabitItemId, d.Date })
				.ToList();

			foreach (var group in completedHabitDays.GroupBy(x => x.Date.Date))
			{
				if (dailyCounts.ContainsKey(group.Key))
				{
					dailyCounts[group.Key] += group.Select(x => x.HabitItemId).Distinct().Count();
				}
			}

			var completedMilestones = _dbContext.Milestones
				.AsNoTracking()
				.Where((MilestoneItem m) => m.IsCompleted && m.CompletedAt.HasValue && m.CompletedAt.Value >= startDate && m.CompletedAt.Value < endDateExclusive)
				.Select((MilestoneItem m) => new { m.Id, CompletedDate = m.CompletedAt!.Value })
				.ToList();

			foreach (var group in completedMilestones.GroupBy(x => x.CompletedDate.Date))
			{
				if (dailyCounts.ContainsKey(group.Key))
				{
					dailyCounts[group.Key] += group.Select(x => x.Id).Distinct().Count();
				}
			}

			var completedTasks = _dbContext.Tasks
				.AsNoTracking()
				.Where((TaskItem t) => t.IsCompleted && t.CompletedAt.HasValue && t.CompletedAt.Value >= startDate && t.CompletedAt.Value < endDateExclusive)
				.Select((TaskItem t) => new { t.Id, CompletedDate = t.CompletedAt!.Value })
				.ToList();

			foreach (var group in completedTasks.GroupBy(x => x.CompletedDate.Date))
			{
				if (dailyCounts.ContainsKey(group.Key))
				{
					dailyCounts[group.Key] += group.Select(x => x.Id).Distinct().Count();
				}
			}
		}
		catch
		{
		}

		while (Past7DaysActivity.Count < 7)
		{
			Past7DaysActivity.Add(new DailyActivityItem());
		}
		while (Past7DaysActivity.Count > 7)
		{
			Past7DaysActivity.RemoveAt(Past7DaysActivity.Count - 1);
		}

		int maxCount = dailyCounts.Values.Count > 0 ? dailyCounts.Values.Max() : 0;
		HasPast7DaysActivity = maxCount > 0;

		const double maxBarHeight = 30.0;
		const double minActiveBarHeight = 6.0;
		const double minEmptyBarHeight = 2.0;

		for (int i = 0; i < 7; i++)
		{
			DateTime dayDate = startDate.AddDays(i);
			int count = dailyCounts.TryGetValue(dayDate, out int c) ? c : 0;
			double barHeight = (maxCount > 0 && count > 0)
				? Math.Max(minActiveBarHeight, Math.Round((double)count / (double)maxCount * maxBarHeight, 1))
				: minEmptyBarHeight;

			DailyActivityItem item = Past7DaysActivity[i];
			item.Date = dayDate;
			item.DayLabel = dayDate.ToString("ddd", CultureInfo.InvariantCulture).Substring(0, 1);
			item.IsToday = (dayDate == today);
			item.ActivityCount = count;
			item.Score = barHeight;
		}
	}

	private bool IsOverdue(TaskItem task)
	{
		return task.DueDate.HasValue && task.DueDate.Value.Date < CurrentDate && !task.IsCompleted;
	}

	private bool IsToday(TaskItem task)
	{
		return task.DueDate.HasValue && task.DueDate.Value.Date == CurrentDate;
	}

	private bool IsThisWeek(TaskItem task)
	{
		if (!task.DueDate.HasValue)
		{
			return false;
		}
		DateTime date = task.DueDate.Value.Date;
		if (date < CurrentWeekStart || date >= NextWeekStart || date == CurrentDate)
		{
			return false;
		}
		return !IsOverdue(task);
	}

	private bool IsLater(TaskItem task)
	{
		return !IsOverdue(task) && !IsToday(task) && !IsThisWeek(task);
	}

	public void Dispose()
	{
		if (_isDisposed)
		{
			return;
		}
		_isDisposed = true;
		if (_timer != null)
		{
			_timer.Stop();
			_timer.Tick -= Timer_Tick;
		}
		AllTasks.CollectionChanged -= AllTasks_CollectionChanged;
		Tasks.CollectionChanged -= Tasks_CollectionChanged;
		Goals.CollectionChanged -= Goals_CollectionChanged;
		Habits.CollectionChanged -= Habits_CollectionChanged;
		Notes.CollectionChanged -= Notes_CollectionChanged;

		foreach (TaskItem item in _subscribedTasks)
		{
			item.PropertyChanged -= Task_PropertyChanged;
		}
		_subscribedTasks.Clear();

		foreach (TaskItem item in _subscribedAllTasks)
		{
			item.PropertyChanged -= AllTask_PropertyChanged;
		}
		_subscribedAllTasks.Clear();

		foreach (GoalItem item in _subscribedGoals)
		{
			item.PropertyChanged -= Goal_PropertyChanged;
		}
		_subscribedGoals.Clear();

		foreach (HabitItem item in _subscribedHabits)
		{
			item.PropertyChanged -= Habit_PropertyChanged;
		}
		_subscribedHabits.Clear();

		foreach (DailyProgressItem dp in _subscribedDailyProgressItems)
		{
			dp.PropertyChanged -= DailyProgressItem_PropertyChanged;
		}
		_subscribedDailyProgressItems.Clear();

		foreach (NoteItem item in _subscribedNotes)
		{
			item.PropertyChanged -= Note_PropertyChanged;
		}
		_subscribedNotes.Clear();

		_dbContext?.Dispose();
		GC.SuppressFinalize(this);
	}

	protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}
}
