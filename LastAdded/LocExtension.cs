using System.Windows.Markup;

namespace LastAdded;

/// <summary>XAML access to a UI text: <c>Header="{local:Loc Menu_File}"</c>. Resolved when the window is created.</summary>
[MarkupExtensionReturnType(typeof(string))]
public class LocExtension : MarkupExtension
{
    public LocExtension(string key)
    {
        Key = key;
    }

    public string Key { get; set; }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return Loc.Get(Key);
    }
}
