using System.Windows;

namespace LastAdded;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Must run before base.OnStartup: that creates the StartupUri window, whose XAML resolves texts.
        var settings = new SettingsStore().Load();
        Loc.SetLanguage(settings.Language);
        Theme.Apply(settings.Theme);
        base.OnStartup(e);
    }
}
