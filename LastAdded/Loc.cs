using System.Diagnostics;
using System.Globalization;
using System.Resources;

namespace LastAdded;

/// <summary>
/// Looks up UI texts in the Strings resources (English neutral, German and French satellites) and
/// holds the active UI language. English is the default and the fallback for any missing text.
/// </summary>
public static class Loc
{
    public const string DefaultLanguage = "en";

    private static readonly ResourceManager Resources = new("LastAdded.Resources.Strings", typeof(Loc).Assembly);

    /// <summary>The languages offered in the settings dialog; the first one is the default.</summary>
    public static IReadOnlyList<LanguageOption> Languages { get; } =
    [
        new("en", "English"),
        new("de", "Deutsch"),
        new("fr", "Français")
    ];

    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo(DefaultLanguage);

    /// <summary>The code of the active language.</summary>
    public static string Language => Culture.TwoLetterISOLanguageName;

    /// <summary>Returns <paramref name="code"/> when it is a supported language, otherwise the default.</summary>
    public static string Normalize(string? code)
    {
        var match = Languages.FirstOrDefault(language =>
            string.Equals(language.Code, code, StringComparison.OrdinalIgnoreCase));
        return match?.Code ?? DefaultLanguage;
    }

    /// <summary>Activates a language for texts and for culture-dependent formatting; unknown codes select English.</summary>
    public static void SetLanguage(string? code)
    {
        Culture = CultureInfo.GetCultureInfo(Normalize(code));
        CultureInfo.CurrentUICulture = Culture;
        CultureInfo.DefaultThreadCurrentUICulture = Culture;
    }

    /// <summary>Returns the text for <paramref name="key"/>; a missing key yields the key itself so the gap is visible.</summary>
    public static string Get(string key)
    {
        var text = Resources.GetString(key, Culture);
        if (text is null)
        {
            Debug.Print("Missing UI text: {0}", key);
            return key;
        }

        return text;
    }

    /// <summary>Returns the text for <paramref name="key"/> with <see cref="string.Format(string, object[])"/> arguments applied.</summary>
    public static string Format(string key, params object?[] args)
    {
        return string.Format(Culture, Get(key), args);
    }
}
