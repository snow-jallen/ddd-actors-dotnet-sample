namespace IntF.Shipping.App;

/// <summary>
/// The one page: what the installed package says about itself. AppInfo reads the manifest that
/// StoreVersion.targets wrote, so a tester can tell builds apart without adb (section F.3).
/// </summary>
public sealed class VersionPage : ContentPage
{
    public VersionPage()
    {
        Title = "About this build";
        Content = new VerticalStackLayout
        {
            Padding = 24,
            Spacing = 8,
            Children =
            {
                new Label { Text = AppInfo.Current.Name, FontSize = 24 },
                new Label { Text = $"Version {AppInfo.Current.VersionString}" },
                new Label { Text = $"Build {AppInfo.Current.BuildString}" },
#if DEBUG
                new Label { Text = "Debug build: not for testers" },
#endif
            },
        };
    }
}
