using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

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
                top.InsetsManager.DisplayEdgeToEdgePreference = true;
                var p = top.InsetsManager.SafeAreaPadding;
                Padding = new Thickness(0, p.Top > 0 ? p.Top : 32, 0, p.Bottom);
                top.InsetsManager.SafeAreaChanged += (_, e) =>
                    Padding = new Thickness(0, e.SafeAreaPadding.Top > 0 ? e.SafeAreaPadding.Top : 32, 0, e.SafeAreaPadding.Bottom);
            }
            else Padding = new Thickness(0, 32, 0, 0);
        };
    }
}
