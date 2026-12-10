using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LastAdded;

/// <summary>
/// Manages the list of storage folders (add / edit / remove). The same window doubles as a
/// read-only picker when constructed with a fixed list and a title.
/// </summary>
public partial class FoldersWindow : Window
{
    private readonly bool _pickMode;

    /// <summary>Editing mode: starts from <paramref name="folders"/>; the result is in <see cref="Folders"/>.</summary>
    public FoldersWindow(IEnumerable<string> folders)
    {
        InitializeComponent();
        foreach (var folder in folders)
        {
            FolderList.Items.Add(folder);
        }

        UpdateButtons();
    }

    /// <summary>Pick mode: the user chooses one of <paramref name="folders"/>; the result is in <see cref="SelectedFolder"/>.</summary>
    public FoldersWindow(IEnumerable<string> folders, string title) : this(folders)
    {
        _pickMode = true;
        Title = title;
        HintText.Text = "Choisissez le dossier concerné.";
        CrudButtons.Visibility = Visibility.Collapsed;
        FolderList.SelectedIndex = 0;
        UpdateButtons();
    }

    /// <summary>The edited folder list (edit mode).</summary>
    public IReadOnlyList<string> Folders => FolderList.Items.Cast<string>().ToList();

    /// <summary>The chosen folder (pick mode); null when nothing is selected.</summary>
    public string? SelectedFolder => FolderList.SelectedItem as string;

    private void UpdateButtons()
    {
        var hasSelection = FolderList.SelectedItem != null;
        BtnEdit.IsEnabled = hasSelection;
        BtnRemove.IsEnabled = hasSelection;
        BtnOk.IsEnabled = !_pickMode || hasSelection;
    }

    private void FolderList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateButtons();
    }

    private void FolderList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (FolderList.SelectedItem is null)
        {
            return;
        }

        if (_pickMode)
        {
            DialogResult = true;
        }
        else
        {
            BtnEdit_Click(sender, e);
        }
    }

    /// <summary>Asks for a folder; returns the normalized path, or null on cancel or rejected input.</summary>
    private string? BrowseFolder(string? initial)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Choisir un dossier de séries",
            Multiselect = false
        };

        if (!string.IsNullOrEmpty(initial) && Directory.Exists(initial))
        {
            dialog.InitialDirectory = initial;
        }

        if (dialog.ShowDialog(this) != true)
        {
            return null;
        }

        try
        {
            return SettingsStore.NormalizeFolder(dialog.FolderName);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            MessageBox.Show(this, $"Dossier invalide :\n{ex.Message}", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return null;
        }
    }

    private bool IsDuplicate(string folder, int ignoreIndex = -1)
    {
        for (var i = 0; i < FolderList.Items.Count; i++)
        {
            if (i != ignoreIndex && string.Equals((string)FolderList.Items[i], folder, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(this, "Ce dossier est déjà dans la liste.", Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return true;
            }
        }

        return false;
    }

    private void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        var folder = BrowseFolder(null);
        if (folder is null || IsDuplicate(folder))
        {
            return;
        }

        FolderList.SelectedIndex = FolderList.Items.Add(folder);
    }

    private void BtnEdit_Click(object sender, RoutedEventArgs e)
    {
        var index = FolderList.SelectedIndex;
        if (index < 0)
        {
            return;
        }

        var folder = BrowseFolder((string)FolderList.Items[index]);
        if (folder is null || IsDuplicate(folder, index))
        {
            return;
        }

        FolderList.Items[index] = folder;
        FolderList.SelectedIndex = index;
    }

    private void BtnRemove_Click(object sender, RoutedEventArgs e)
    {
        var index = FolderList.SelectedIndex;
        if (index < 0)
        {
            return;
        }

        FolderList.Items.RemoveAt(index);
        FolderList.SelectedIndex = Math.Min(index, FolderList.Items.Count - 1);
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
