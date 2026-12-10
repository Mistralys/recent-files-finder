namespace LastAdded;

/// <summary>A selectable color theme: its stored code and its localized display name.</summary>
public record ThemeOption(string Code, string DisplayName)
{
    /// <summary>Shown by the theme ComboBox.</summary>
    public override string ToString() => DisplayName;
}
