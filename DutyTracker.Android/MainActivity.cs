using Android.App;
using Android.Content.PM;
using Avalonia;
using Avalonia.Android;

namespace DutyTracker.Android;

[Activity(Label = "Дежурства 1-ПО-2", Theme = "@style/Theme.AppCompat.NoActionBar", MainLauncher = true, ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity<App>
{
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) => base.CustomizeAppBuilder(builder).WithInterFont();
}
