using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using TaskPlanner.Models;

namespace TaskPlanner.ViewModels
{
    // ─────────────────────────────────────────────────────────────
    // RelayCommand (нетипизированный)
    // ─────────────────────────────────────────────────────────────
    public class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute;
        private readonly Func<object?, bool>? _canExecute;

        public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public bool CanExecute(object? p) => _canExecute?.Invoke(p) ?? true;
        public void Execute(object? p) => _execute(p);

        public event EventHandler? CanExecuteChanged;
        public void RaiseCanExecuteChanged() =>
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    // ─────────────────────────────────────────────────────────────
    // RelayCommand<T> (типизированный, для кнопок внутри DataTemplate)
    // ─────────────────────────────────────────────────────────────
    public class RelayCommand<T> : ICommand
    {
        private readonly Action<T> _execute;
        private readonly Func<T, bool>? _canExecute;

        public RelayCommand(Action<T> execute, Func<T, bool>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public bool CanExecute(object? p) => p is T t ? (_canExecute?.Invoke(t) ?? true) : true;
        public void Execute(object? p) { if (p is T t) _execute(t); }

        public event EventHandler? CanExecuteChanged;
        public void RaiseCanExecuteChanged() =>
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    // ─────────────────────────────────────────────────────────────
    // MainViewModel
    // ─────────────────────────────────────────────────────────────
    public class MainViewModel : INotifyPropertyChanged
    {
        // Путь к JSON-файлу рядом с exe
        private static readonly string SavePath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tasks.json");

        private readonly DispatcherTimer _timer;

        private string _currentTime = string.Empty;
        private string _newTaskTitle = string.Empty;
        private DateTime _newTaskDeadline = DateTime.Now.AddDays(1);
        private string _selectedFilter = "Все";

        // Исходная коллекция всех задач
        public ObservableCollection<TaskItem> Tasks { get; } = new();

        // Отфильтрованное представление для ItemsControl
        public ICollectionView TasksView { get; }

        // ── Фильтры ──────────────────────────────────────────────
        public string[] FilterOptions { get; } = { "Все", "Активные", "Просроченные", "Выполненные" };

        public string SelectedFilter
        {
            get => _selectedFilter;
            set
            {
                _selectedFilter = value;
                OnPropertyChanged(nameof(SelectedFilter));
                TasksView.Refresh();
            }
        }

        // ── Текущее время ─────────────────────────────────────────
        public string CurrentTime
        {
            get => _currentTime;
            set { _currentTime = value; OnPropertyChanged(nameof(CurrentTime)); }
        }

        // ── Форма добавления ──────────────────────────────────────
        public string NewTaskTitle
        {
            get => _newTaskTitle;
            set
            {
                _newTaskTitle = value;
                OnPropertyChanged(nameof(NewTaskTitle));
                AddTaskCommand.RaiseCanExecuteChanged();
            }
        }

        public DateTime NewTaskDeadline
        {
            get => _newTaskDeadline;
            set { _newTaskDeadline = value; OnPropertyChanged(nameof(NewTaskDeadline)); }
        }

        // ── Команды ───────────────────────────────────────────────
        public RelayCommand AddTaskCommand { get; }
        public RelayCommand<TaskItem> RemoveTaskCommand { get; }
        public RelayCommand<TaskItem> CompleteTaskCommand { get; }
        public RelayCommand SaveCommand { get; }

        // ── Конструктор ───────────────────────────────────────────
        public MainViewModel()
        {
            AddTaskCommand = new RelayCommand(
                _ => AddTask(),
                _ => !string.IsNullOrWhiteSpace(NewTaskTitle)
            );

            RemoveTaskCommand = new RelayCommand<TaskItem>(task =>
            {
                Tasks.Remove(task);
                SaveToJson();
            });

            CompleteTaskCommand = new RelayCommand<TaskItem>(task =>
            {
                task.IsCompleted = true;
                task.Refresh();
                SaveToJson();
            });

            SaveCommand = new RelayCommand(_ => SaveToJson());

            // Настраиваем фильтруемое представление
            TasksView = CollectionViewSource.GetDefaultView(Tasks);
            TasksView.Filter = FilterTask;

            // Таймер — каждую секунду
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += OnTimerTick;
            _timer.Start();

            UpdateCurrentTime();

            // Загружаем сохранённые задачи, или демо-данные
            if (!LoadFromJson())
            {
                Tasks.Add(new TaskItem { Title = "Сдать лабораторную работу", Deadline = DateTime.Now.AddHours(3) });
                Tasks.Add(new TaskItem { Title = "Купить продукты",            Deadline = DateTime.Now.AddDays(2) });
                Tasks.Add(new TaskItem { Title = "Просроченная задача",        Deadline = DateTime.Now.AddHours(-5) });
            }
        }

        // ── Таймер ────────────────────────────────────────────────
        private void OnTimerTick(object? sender, EventArgs e)
        {
            UpdateCurrentTime();
            foreach (var task in Tasks)
                task.Refresh();
        }

        private void UpdateCurrentTime()
        {
            var culture = new System.Globalization.CultureInfo("ru-RU");
            CurrentTime = DateTime.Now.ToString("dddd, dd MMMM yyyy | HH:mm:ss", culture);
        }

        // ── Добавление задачи ─────────────────────────────────────
        private void AddTask()
        {
            Tasks.Add(new TaskItem
            {
                Title    = NewTaskTitle.Trim(),
                Deadline = NewTaskDeadline
            });
            NewTaskTitle    = string.Empty;
            NewTaskDeadline = DateTime.Now.AddDays(1);
            SaveToJson();
        }

        // ── Фильтрация ────────────────────────────────────────────
        private bool FilterTask(object obj)
        {
            if (obj is not TaskItem task) return false;
            return SelectedFilter switch
            {
                "Активные"     => !task.IsCompleted && !task.IsOverdue,
                "Просроченные" => task.IsOverdue,
                "Выполненные"  => task.IsCompleted,
                _              => true   // "Все"
            };
        }

        // ── JSON сохранение / загрузка ────────────────────────────
        private void SaveToJson()
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(Tasks.ToList(), options);
                File.WriteAllText(SavePath, json);
            }
            catch { /* тихо игнорируем ошибки записи */ }
        }

        private bool LoadFromJson()
        {
            try
            {
                if (!File.Exists(SavePath)) return false;
                string json = File.ReadAllText(SavePath);
                var list = JsonSerializer.Deserialize<List<TaskItem>>(json);
                if (list is null || list.Count == 0) return false;
                foreach (var t in list)
                    Tasks.Add(t);
                return true;
            }
            catch { return false; }
        }

        // ── INotifyPropertyChanged ────────────────────────────────
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
