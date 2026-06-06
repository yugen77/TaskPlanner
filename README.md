# TaskPlanner — Планировщик задач (WPF / C#)

Практическое занятие: **«Разработка программы с использованием данных типа дата/время и вывод на печать»**

---

## Структура проекта

```
TaskPlanner/
├── TaskPlanner.sln
└── TaskPlanner/
    ├── TaskPlanner.csproj        (.NET 8, WPF)
    ├── App.xaml / App.xaml.cs
    ├── Models/
    │   └── TaskItem.cs           — модель задачи (DateTime, TimeSpan, INotifyPropertyChanged)
    ├── ViewModels/
    │   └── MainViewModel.cs      — ViewModel (таймер, команды, фильтр, JSON)
    ├── Views/
    │   ├── MainWindow.xaml       — XAML-интерфейс
    │   └── MainWindow.xaml.cs    — code-behind (фильтры, печать)
    └── Converters/
        └── DeadlineColorConverter.cs  — IValueConverter (цвет по статусу)
```

---

## Как запустить

1. **Visual Studio 2022** с компонентом **.NET desktop development**.
2. Открыть `TaskPlanner.sln`.
3. Нажать **F5**.

Требования: **.NET 8 SDK** (Windows).

---

## Реализованный функционал

### Основное задание
| Функция | Реализация |
|---|---|
| Текущие дата и время (каждую секунду) | `DispatcherTimer` + `DateTime.Now.ToString(...)` с `CultureInfo("ru-RU")` |
| Добавление задач с дедлайном | `TextBox` + `DatePicker` + команда `AddTaskCommand` |
| Вычисление времени до дедлайна | `TimeSpan = Deadline - DateTime.Now` |
| Подсветка просроченных задач | `DeadlineColorConverter` (красный / бирюзовый) |
| Кнопка «Готово» | `CompleteTaskCommand` → зачёркивает + показывает «Выполнено» |
| Кнопка «Удалить» | `RemoveTaskCommand` |
| Вывод на печать | `PrintDialog` + `FlowDocument` с таблицей задач |

### Дополнительные задания (повышенная сложность)
| Функция | Реализация |
|---|---|
| Фильтрация: Все / Активные / Просроченные / Выполненные | `ICollectionView` + `CollectionViewSource.GetDefaultView` |
| Сохранение в JSON при каждом изменении | `System.Text.Json.JsonSerializer` → `tasks.json` рядом с exe |
| Загрузка при старте | Автоматически при запуске приложения |

---

## Типы дата/время (из задания)
- `DateTime` — хранение дедлайна, текущего времени
- `TimeSpan` — вычисление разницы `Deadline - DateTime.Now`
- `CultureInfo("ru-RU")` — форматирование на русском языке
- `DispatcherTimer` — обновление каждую секунду
