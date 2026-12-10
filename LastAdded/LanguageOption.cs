namespace LastAdded;

/// <summary>A selectable UI language: its culture code and its name written in that language.</summary>
public record LanguageOption(string Code, string NativeName)
{
    /// <summary>Shown by the language ComboBox.</summary>
    public override string ToString() => NativeName;
}
