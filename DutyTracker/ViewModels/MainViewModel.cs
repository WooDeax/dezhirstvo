using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DutyTracker.Models;
using DutyTracker.Services;

namespace DutyTracker.ViewModels;

public partial class WeekDayTabViewModel : ObservableObject
{
    public string ShortLabel { get; init; } = "";
    public string FullLabel { get; init; } = "";
    public int DowIndex { get; init; }
    public DateOnly Date { get; init; }
    public string ShortDateLabel => $"{Date.Day:D2}.{Date.Month:D2}";
}

public class ParticipantRowViewModel
{
    public required Participant Person { get; init; }
    public string DutyDateLabel { get; init; } = "—";
    public string? ActiveBadge { get; init; }
}

public partial class MainViewModel : ObservableObject
{
    private readonly IReadOnlyList<Participant> _allParticipants = DutyCalculator.BuildParticipants();
    private readonly DateOnly _startDate = DutyCalculator.DefaultStartDate;
    private WeekSchedule? _currentWeek;

    [ObservableProperty] private int _selectedTabIndex;
    [ObservableProperty] private bool _isSettingsOpen;
    [ObservableProperty] private string _groupName = DutyCalculator.GroupName;
    [ObservableProperty] private bool _isSwitchedToNextDay;
    [ObservableProperty] private string _todaySubheader = "";
    [ObservableProperty] private string _effectiveHeading = "";
    [ObservableProperty] private DutyAssignment? _currentAssignment;
    [ObservableProperty] private DutyAssignment? _nextAssignment;
    [ObservableProperty] private string _weekRangeLabel = "";
    [ObservableProperty] private string _selectedScheduleDayTitle = "";
    [ObservableProperty] private DutyAssignment? _selectedScheduleAssignment;
    [ObservableProperty] private string _searchQuery = "";

    public ObservableCollection<WeekDayTabViewModel> WeekDayTabs { get; } = [];
    public ObservableCollection<DutyAssignment> WeekAssignments { get; } = [];
    public ObservableCollection<ParticipantRowViewModel> FilteredParticipants { get; } = [];

    public MainViewModel() => RefreshAll();

    public void RefreshAll()
    {
        var lookup = DutyCalculator.BuildTodayLookup(_allParticipants, _startDate, DateTime.Now);
        var info = lookup.EffectiveDateInfo;
        IsSwitchedToNextDay = info.IsSwitchedToNextDay;
        TodaySubheader = $"Сегодня: {info.TodayDayOfWeek.ToLowerInvariant()}, {info.TodayDateFormatted}";
        EffectiveHeading = $"{info.EffectiveDayOfWeek}, {info.EffectiveDateFormatted}";
        CurrentAssignment = lookup.CurrentAssignment;
        NextAssignment = lookup.NextAssignment;

        _currentWeek = DutyCalculator.GetWeekSchedule(_allParticipants, info.EffectiveDate, _startDate);
        WeekRangeLabel = _currentWeek.WeekRangeLabel;
        WeekAssignments.Clear();
        foreach (var d in _currentWeek.Days) WeekAssignments.Add(d);

        WeekDayTabs.Clear();
        string[] shorts = ["Пн", "Вт", "Ср", "Чт", "Пт", "Сб"], fulls = ["Понедельник", "Вторник", "Среда", "Четверг", "Пятница", "Суббота"];
        for (int i = 0; i < 6; i++)
            WeekDayTabs.Add(new WeekDayTabViewModel { ShortLabel = shorts[i], FullLabel = fulls[i], DowIndex = i + 1, Date = _currentWeek.WeekKey.AddDays(i) });

        SelectScheduleDay(info.EffectiveDate.DayOfWeek == DayOfWeek.Sunday ? 1 : (int)info.EffectiveDate.DayOfWeek);
        RebuildParticipantsList(info);
    }

    [RelayCommand] private void GoToSchedule() => SelectedTabIndex = 1;
    [RelayCommand] private void SelectTab(string idx) { if (int.TryParse(idx, out var i)) SelectedTabIndex = i; }
    [RelayCommand] private void ClearSearch() => SearchQuery = "";
    [RelayCommand] private void OpenSettings() => IsSettingsOpen = true;
    [RelayCommand] private void CloseSettings() => IsSettingsOpen = false;

    [RelayCommand]
    private void SelectScheduleDay(int dowIndex)
    {
        if (_currentWeek == null) return;
        var tab = WeekDayTabs.FirstOrDefault(t => t.DowIndex == dowIndex) ?? WeekDayTabs.First();
        SelectedScheduleDayTitle = $"{tab.FullLabel}, {DutyCalculator.FormatLongDate(tab.Date)}";
        SelectedScheduleAssignment = _currentWeek.Days.FirstOrDefault(d => (int)d.Date.DayOfWeek == dowIndex);
    }

    partial void OnSearchQueryChanged(string value) => RebuildParticipantsList(DutyCalculator.GetEffectiveDateInfo(DateTime.Now));

    private void RebuildParticipantsList(EffectiveDateInfo info)
    {
        if (_currentWeek == null) return;
        var map = new Dictionary<string, DutyAssignment>();
        foreach (var d in _currentWeek.Days) { map.TryAdd(d.FirstDuty.Id, d); if (d.SecondDuty != null) map.TryAdd(d.SecondDuty.Id, d); }

        var q = SearchQuery.Trim().ToLowerInvariant().Replace('ё', 'е');
        var list = string.IsNullOrEmpty(q) ? _allParticipants : _allParticipants.Where(p => p.FullName.ToLowerInvariant().Replace('ё', 'е').Contains(q) || p.OrderIndex.ToString() == q);

        FilteredParticipants.Clear();
        foreach (var p in list)
        {
            map.TryGetValue(p.Id, out var a);
            bool active = a != null && a.Date == info.EffectiveDate;
            string? badge = active && a != null ? (a.Date == info.CurrentCalendarDate ? "— дежурит сегодня" : a.Date == info.TomorrowDate ? "— дежурит завтра" : $"— дежурит в {a.DayOfWeekFull.ToLowerInvariant()}") : null;
            FilteredParticipants.Add(new ParticipantRowViewModel { Person = p, DutyDateLabel = a != null ? $"{a.DayOfWeekShort}, {a.FormattedShortDate}" : "—", ActiveBadge = badge });
        }
    }

    [RelayCommand]
    private void SetTheme(string mode)
    {
        if (Application.Current is null) return;
        Application.Current.RequestedThemeVariant = mode switch { "Light" => ThemeVariant.Light, "Dark" => ThemeVariant.Dark, _ => ThemeVariant.Default };
    }
}
