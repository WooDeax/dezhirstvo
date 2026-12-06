using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using DutyTracker.ViewModels;

namespace DutyTracker.Views;

public partial class MainView : UserControl
{
    public MainView()
    {
        AvaloniaXamlLoader.Load(this);
        this.AttachedToVisualTree += (_, _) =>
        {
            var top = TopLevel.GetTopLevel(this);
            if (top?.InsetsManager != null)
            {
                top.InsetsManager.DisplayEdgeToEdge = true;
                var p = top.InsetsManager.SafeAreaPadding;
                Padding = new Thickness(0, p.Top > 0 ? p.Top : 36, 0, p.Bottom);
                top.InsetsManager.SafeAreaChanged += (_, e) => Padding = new Thickness(0, e.SafeAreaPadding.Top > 0 ? e.SafeAreaPadding.Top : 36, 0, e.SafeAreaPadding.Bottom);
            }
            else Padding = new Thickness(0, 36, 0, 0);
        };
    }
    private void OnBackdropTapped(object? sender, TappedEventArgs e) { if (e.Source == sender && DataContext is MainViewModel vm) vm.CloseSettingsCommand.Execute(null); }
    private void OnScheduleRowTapped(object? sender, TappedEventArgs e) { if (sender is Control { DataContext: WeekAssignmentRowViewModel row } && DataContext is MainViewModel vm) vm.SelectScheduleDayCommand.Execute(row.DowIndex); }
}
