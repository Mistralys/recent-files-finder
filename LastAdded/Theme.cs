using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace LastAdded;

/// <summary>
/// Applies the Light/Dark/System color theme. The WPF Fluent theme restyles the standard controls;
/// the few app-specific brushes (see App.xaml) are swapped here to match.
/// </summary>
public static class Theme
{
    public const string FollowSystem = "system";
    public const string Light = "light";
    public const string Dark = "dark";
    public const string DefaultTheme = Dark;

    private static readonly string[] Codes = [FollowSystem, Light, Dark];

    /// <summary>The code of the theme applied last.</summary>
    public static string Current { get; private set; } = DefaultTheme;

    /// <summary>Returns <paramref name="code"/> when it is a known theme, otherwise the default.</summary>
    public static string Normalize(string? code)
    {
        var match = Codes.FirstOrDefault(known => string.Equals(known, code, StringComparison.OrdinalIgnoreCase));
        return match ?? DefaultTheme;
    }

    /// <summary>The themes offered in the settings dialog, named in the active UI language.</summary>
    public static IReadOnlyList<ThemeOption> GetOptions() =>
    [
        new(FollowSystem, Loc.Get("Theme_System")),
        new(Light, Loc.Get("Theme_Light")),
        new(Dark, Loc.Get("Theme_Dark"))
    ];

    /// <summary>Applies a theme to every window of the running application; unknown codes select System.</summary>
    public static void Apply(string? code)
    {
        Current = Normalize(code);
        var app = Application.Current;
        if (app is null)
        {
            return;
        }

#pragma warning disable WPF0001 // ThemeMode is experimental in .NET 10.
        app.ThemeMode = Current switch
        {
            Dark => ThemeMode.Dark,
            Light => ThemeMode.Light,
            _ => ThemeMode.System
        };
#pragma warning restore WPF0001

        ApplyBrushes(app, IsDark(Current));
    }

    private static bool IsDark(string code) => code switch
    {
        Dark => true,
        Light => false,
        _ => SystemPrefersDark()
    };

    /// <summary>Reads the Windows "app mode" setting; any failure means light.</summary>
    private static bool SystemPrefersDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            Debug.Print("System theme could not be read: {0}", ex.Message);
            return false;
        }
    }

    private static void ApplyBrushes(Application app, bool dark)
    {
        Set(app, "LoadingOverlayBrush", dark ? "#E6202020" : "#E6FFFFFF");
        Set(app, "StatusErrorBrush", dark ? "#FFFF6B6B" : "#FFB00020");
        Set(app, "SplitterBrush", dark ? "#FF3A3A3A" : "#FFFFFFFF");
        Set(app, "GridBorderBrush", dark ? "#FF4A6A8A" : "#FF688CAF");
        Set(app, "SecondaryTextBrush", dark ? "#FFA0A0A0" : "#FF808080");
    }

    private static void Set(Application app, string key, string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        app.Resources[key] = brush;
    }
}
