namespace LastAdded;

public class AppSettings
{
    public List<string> Folders { get; set; } = [];

    /// <summary>UI language code (see <see cref="Loc.Languages"/>); a missing or unknown value means English.</summary>
    public string Language { get; set; } = Loc.DefaultLanguage;

    /// <summary>Color theme code (see <see cref="Theme"/>); a missing or unknown value means dark.</summary>
    public string Theme { get; set; } = LastAdded.Theme.DefaultTheme;
}
