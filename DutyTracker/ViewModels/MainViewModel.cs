using System.Collections.ObjectModel;
using System.Net.NetworkInformation;
using System.Text.Json;
using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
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
    [ObservableProperty] private bool _isSelected;
    [ObservableProperty] private bool _isTomorrow;
    public IBrush CardBg => IsSelected ? SolidColorBrush.Parse(MainViewModel.IsDarkNow ? "#FFFFFF" : "#171717") : IsTomorrow ? SolidColorBrush.Parse(MainViewModel.IsDarkNow ? "#404040" : "#D4D4D4") : Brushes.Transparent;
    public IBrush CardFg => IsSelected ? SolidColorBrush.Parse(MainViewModel.IsDarkNow ? "#171717" : "#FFFFFF") : SolidColorBrush.Parse(MainViewModel.IsDarkNow ? "#F5F5F5" : "#171717");
    public IBrush CardBorder => IsSelected ? Brushes.Transparent : SolidColorBrush.Parse(MainViewModel.IsDarkNow ? "#525252" : "#D4D4D4");
    public void NotifyTheme() { OnPropertyChanged(nameof(CardBg)); OnPropertyChanged(nameof(CardFg)); OnPropertyChanged(nameof(CardBorder)); }
}

public partial class WeekAssignmentRowViewModel : ObservableObject
{
    public required DutyAssignment Item { get; init; }
    public int DowIndex => (int)Item.Date.DayOfWeek;
    public bool IsActiveDay { get; init; }
    public string ActiveStatusLabel { get; init; } = "";
    [ObservableProperty] private bool _isSelected;
    public IBrush RowBg => IsSelected ? SolidColorBrush.Parse(MainViewModel.IsDarkNow ? "#262626" : "#E5E5E5") : Brushes.Transparent;
    public void NotifyTheme() => OnPropertyChanged(nameof(RowBg));
}

public class ParticipantRowViewModel
{
    public required Participant Person { get; init; }
    public string DutyDateLabel { get; init; } = "—";
    public string? ActiveBadge { get; init; }
    public bool IsActive { get; init; }
    public IBrush RowBg => IsActive ? SolidColorBrush.Parse(MainViewModel.IsDarkNow ? "#262626" : "#D4D4D4") : Brushes.Transparent;
}

public partial class MainViewModel : ObservableObject
{
    public static bool IsDarkNow { get; private set; } = true;
    private static readonly string SettingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "duty_tracker_settings.json");

    private readonly IReadOnlyList<Participant> _allParticipants = DutyCalculator.BuildParticipants();
    private readonly DateOnly _startDate = DutyCalculator.DefaultStartDate;
    private WeekSchedule? _currentWeek;

    [ObservableProperty] private int _selectedTabIndex;
    [ObservableProperty] private bool _isSettingsOpen;
    [ObservableProperty] private bool _isOffline;
    [ObservableProperty] private string _themeMode = "dark";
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

    public bool IsEmptySearchResult => !string.IsNullOrWhiteSpace(SearchQuery) && FilteredParticipants.Count == 0;
    public string EmptySearchMessage => $"По запросу «{SearchQuery}» никого нет.";

    public ObservableCollection<WeekDayTabViewModel> WeekDayTabs { get; } = [];
    public ObservableCollection<WeekAssignmentRowViewModel> WeekAssignments { get; } = [];
    public ObservableCollection<ParticipantRowViewModel> FilteredParticipants { get; } = [];

    public IBrush PageBg => SolidColorBrush.Parse(IsDarkNow ? "#0A0A0A" : "#FAFAFA");
    public IBrush CardBg => SolidColorBrush.Parse(IsDarkNow ? "#171717" : "#FFFFFF");
    public IBrush BorderCol => SolidColorBrush.Parse(IsDarkNow ? "#262626" : "#E5E5E5");
    public IBrush PrimaryText => SolidColorBrush.Parse(IsDarkNow ? "#F5F5F5" : "#171717");
    public IBrush MutedText => SolidColorBrush.Parse(IsDarkNow ? "#A3A3A3" : "#737373");
    public IBrush PatronymicText => SolidColorBrush.Parse(IsDarkNow ? "#737373" : "#A3A3A3");
    public IBrush PrimaryBtnBg => SolidColorBrush.Parse(IsDarkNow ? "#FFFFFF" : "#171717");
    public IBrush PrimaryBtnFg => SolidColorBrush.Parse(IsDarkNow ? "#171717" : "#FFFFFF");

    public IBrush Tab0Color => SelectedTabIndex == 0 ? PrimaryText : MutedText;
    public IBrush Tab1Color => SelectedTabIndex == 1 ? PrimaryText : MutedText;
    public IBrush Tab2Color => SelectedTabIndex == 2 ? PrimaryText : MutedText;
    public FontWeight Tab0Weight => SelectedTabIndex == 0 ? FontWeight.SemiBold : FontWeight.Normal;
    public FontWeight Tab1Weight => SelectedTabIndex == 1 ? FontWeight.SemiBold : FontWeight.Normal;
    public FontWeight Tab2Weight => SelectedTabIndex == 2 ? FontWeight.SemiBold : FontWeight.Normal;

    public IBrush ThemeLightBg => ThemeMode == "light" ? SolidColorBrush.Parse(IsDarkNow ? "#262626" : "#E5E5E5") : Brushes.Transparent;
    public IBrush ThemeDarkBg => ThemeMode == "dark" ? SolidColorBrush.Parse(IsDarkNow ? "#262626" : "#E5E5E5") : Brushes.Transparent;
    public IBrush ThemeSystemBg => ThemeMode == "system" ? SolidColorBrush.Parse(IsDarkNow ? "#262626" : "#E5E5E5") : Brushes.Transparent;

    public MainViewModel()
    {
        try { if (File.Exists(SettingsPath)) ThemeMode = JsonDocument.Parse(File.ReadAllText(SettingsPath)).RootElement.GetProperty("theme").GetString() ?? "dark"; } catch { }
        ApplyTheme(ThemeMode, false);
        RefreshAll();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        timer.Tick += (_, _) => RefreshAll();
        timer.Start();
    }

    public void RefreshAll()
    {
        try { IsOffline = !NetworkInterface.GetIsNetworkAvailable(); } catch { IsOffline = false; }
        var lookup = DutyCalculator.BuildTodayLookup(_allParticipants, _startDate, DateTime.Now);
        var info = lookup.EffectiveDateInfo;
        IsSwitchedToNextDay = info.IsSwitchedToNextDay;
        TodaySubheader = $"Сегодня: {info.TodayDayOfWeek.ToLowerInvariant()}, {info.TodayDateFormatted}";
        EffectiveHeading = $"{info.EffectiveDayOfWeek}, {info.EffectiveDateFormatted}";
        CurrentAssignment = lookup.CurrentAssignment;
        NextAssignment = lookup.NextAssignment;

        _currentWeek = DutyCalculator.GetWeekSchedule(_allParticipants, info.EffectiveDate, _startDate);
        WeekRangeLabel = _currentWeek.WeekRangeLabel;
        WeekDayTabs.Clear();
        string[] shorts = ["Пн", "Вт", "Ср", "Чт", "Пт", "Сб"], fulls = ["Понедельник", "Вторник", "Среда", "Четверг", "Пятница", "Суббота"];
        for (int i = 0; i < 6; i++)
        {
            var d = _currentWeek.WeekKey.AddDays(i);
            WeekDayTabs.Add(new WeekDayTabViewModel { ShortLabel = shorts[i], FullLabel = fulls[i], DowIndex = i + 1, Date = d, IsTomorrow = d == info.TomorrowDate });
        }
        WeekAssignments.Clear();
        foreach (var d in _currentWeek.Days)
        {
            string st = d.Date == info.CurrentCalendarDate ? "Дежурят сегодня" : d.Date == info.TomorrowDate ? "Дежурят завтра" : $"Дежурят в {d.DayOfWeekFull.ToLowerInvariant()}";
            WeekAssignments.Add(new WeekAssignmentRowViewModel { Item = d, IsActiveDay = d.Date == info.EffectiveDate, ActiveStatusLabel = st });
        }
        SelectScheduleDay(info.EffectiveDate.DayOfWeek == DayOfWeek.Sunday ? 1 : (int)info.EffectiveDate.DayOfWeek);
        RebuildParticipantsList(info);
    }

    partial void OnSelectedTabIndexChanged(int value)
    {
        OnPropertyChanged(nameof(Tab0Color)); OnPropertyChanged(nameof(Tab1Color)); OnPropertyChanged(nameof(Tab2Color));
        OnPropertyChanged(nameof(Tab0Weight)); OnPropertyChanged(nameof(Tab1Weight)); OnPropertyChanged(nameof(Tab2Weight));
    }

    [RelayCommand] private void GoHome() => SelectedTabIndex = 0;
    [RelayCommand] private void GoToSchedule() => SelectedTabIndex = 1;
    [RelayCommand] private void SelectTab(string idx) { if (int.TryParse(idx, out var i)) SelectedTabIndex = i; }
    [RelayCommand] private void ClearSearch() => SearchQuery = "";
    [RelayCommand] private void OpenSettings() => IsSettingsOpen = true;
    [RelayCommand] private void CloseSettings() => IsSettingsOpen = false;

    [RelayCommand]
    private void SelectScheduleDay(int dowIndex)
    {
        if (_currentWeek == null) return;
        foreach (var t in WeekDayTabs) { t.IsSelected = t.DowIndex == dowIndex; t.NotifyTheme(); }
        foreach (var r in WeekAssignments) { r.IsSelected = r.DowIndex == dowIndex; r.NotifyTheme(); }
        var chosen = WeekDayTabs.FirstOrDefault(t => t.DowIndex == dowIndex) ?? WeekDayTabs.First();
        SelectedScheduleDayTitle = $"{chosen.FullLabel}, {DutyCalculator.FormatLongDate(chosen.Date)}";
        SelectedScheduleAssignment = _currentWeek.Days.FirstOrDefault(d => (int)d.Date.DayOfWeek == dowIndex);
    }

    partial void OnSearchQueryChanged(string value)
    {
        RebuildParticipantsList(DutyCalculator.GetEffectiveDateInfo(DateTime.Now));
        OnPropertyChanged(nameof(IsEmptySearchResult)); OnPropertyChanged(nameof(EmptySearchMessage));
    }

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
            bool act = a != null && a.Date == info.EffectiveDate;
            string? b = act && a != null ? (a.Date == info.CurrentCalendarDate ? "— дежурит сегодня" : a.Date == info.TomorrowDate ? "— дежурит завтра" : $"— дежурит в {a.DayOfWeekFull.ToLowerInvariant()}") : null;
            FilteredParticipants.Add(new ParticipantRowViewModel { Person = p, DutyDateLabel = a != null ? $"{a.DayOfWeekShort}, {a.FormattedShortDate}" : "—", ActiveBadge = b, IsActive = act });
        }
        OnPropertyChanged(nameof(IsEmptySearchResult));
    }

    [RelayCommand] private void SetTheme(string mode) => ApplyTheme(mode, true);

    private void ApplyTheme(string mode, bool save)
    {
        ThemeMode = mode;
        if (Application.Current != null)
        {
            Application.Current.RequestedThemeVariant = mode switch { "light" => ThemeVariant.Light, "dark" => ThemeVariant.Dark, _ => ThemeVariant.Default };
            IsDarkNow = mode == "dark" || (mode == "system" && Application.Current.ActualThemeVariant == ThemeVariant.Dark);
        }
        if (save) { try { File.WriteAllText(SettingsPath, JsonSerializer.Serialize(new { theme = mode })); } catch { } }
        OnPropertyChanged(nameof(PageBg)); OnPropertyChanged(nameof(CardBg)); OnPropertyChanged(nameof(BorderCol));
        OnPropertyChanged(nameof(PrimaryText)); OnPropertyChanged(nameof(MutedText)); OnPropertyChanged(nameof(PatronymicText));
        OnPropertyChanged(nameof(PrimaryBtnBg)); OnPropertyChanged(nameof(PrimaryBtnFg));
        OnPropertyChanged(nameof(Tab0Color)); OnPropertyChanged(nameof(Tab1Color)); OnPropertyChanged(nameof(Tab2Color));
        OnPropertyChanged(nameof(ThemeLightBg)); OnPropertyChanged(nameof(ThemeDarkBg)); OnPropertyChanged(nameof(ThemeSystemBg));
        foreach (var t in WeekDayTabs) t.NotifyTheme();
        foreach (var r in WeekAssignments) r.NotifyTheme();
        if (_currentWeek != null) RebuildParticipantsList(DutyCalculator.GetEffectiveDateInfo(DateTime.Now));
    }
}
