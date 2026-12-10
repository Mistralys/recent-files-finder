using System.Windows;

namespace LastAdded;

/// <summary>Application settings dialog: the UI language and the color theme.</summary>
public partial class SettingsWindow : Window
{
    public SettingsWindow(string currentLanguage, string currentTheme)
    {
        InitializeComponent();
        LanguageBox.ItemsSource = Loc.Languages;
        LanguageBox.SelectedItem = Loc.Languages.First(language => language.Code == Loc.Normalize(currentLanguage));

        var themes = Theme.GetOptions();
        ThemeBox.ItemsSource = themes;
        ThemeBox.SelectedItem = themes.First(theme => theme.Code == Theme.Normalize(currentTheme));
    }

    /// <summary>The language code chosen by the user (valid after OK).</summary>
    public string SelectedLanguage => (LanguageBox.SelectedItem as LanguageOption)?.Code ?? Loc.DefaultLanguage;

    /// <summary>The theme code chosen by the user (valid after OK).</summary>
    public string SelectedTheme => (ThemeBox.SelectedItem as ThemeOption)?.Code ?? Theme.DefaultTheme;

    private void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
