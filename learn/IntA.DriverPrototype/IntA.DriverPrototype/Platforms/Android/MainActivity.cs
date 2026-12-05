using Android.App;
using Android.Content.PM;

namespace IntA.DriverPrototype;

// The template's Android entry point, unchanged except for line breaks. The ConfigurationChanges
// flags keep Android from destroying and recreating the activity on rotation or a theme switch;
// MAUI handles those changes itself (section A.3).
[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation
        | ConfigChanges.UiMode | ConfigChanges.ScreenLayout
        | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
}
