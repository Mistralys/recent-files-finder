using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Navigation;

namespace LastAdded;

/// <summary>About dialog: application name, version, short description, license and project link.</summary>
public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        VersionText.Text = Loc.Format("About_Version", GetVersionText());
    }

    /// <summary>The assembly version (taken from the changelog at build time) as Major.Minor.Build.</summary>
    private static string GetVersionText()
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        return version == null ? "?" : $"{version.Major}.{version.Minor}.{Math.Max(version.Build, 0)}";
    }

    private void WebsiteLink_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        e.Handled = true;
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            // No default browser is registered; the link is a convenience, so fail quietly.
            Debug.WriteLine($"Could not open {e.Uri}: {ex.Message}");
        }
    }
}
