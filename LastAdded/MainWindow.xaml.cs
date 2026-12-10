using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace LastAdded;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    // Only files with these extensions are listed (case-insensitive, leading dot included).
    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mkv", ".mp4", ".m4v", ".avi", ".mov", ".webm", ".wmv", ".flv", ".mpg", ".mpeg",
        ".ts", ".m2ts", ".mts", ".ogv", ".3gp", ".divx", ".vob"
    };

    private const int FileLimit = 1000;
    private const int ProgressInterval = 20;

    private ICollectionView? ItemList;
    private readonly SettingsStore _settingsStore = new();
    private List<MetadataStore> _metadataStores = [];
    private ObservableCollection<FileEntry> _fileEntries = [];
    private bool _saveFailureReported;
    private int _loadVersion;
    private bool _startupHandled;
    private FileEntry? _contextMenuEntry;

    public MainWindow()
    {
        InitializeComponent();

        var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
        if (version != null)
        {
            Title += $" v{version.ToString(3)}";
        }
    }

    public bool HasFilter => SeriesList.SelectedItem != null;

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (_startupHandled)
        {
            return;
        }

        _startupHandled = true;

        // Nothing to scan yet: invite the user to configure a folder right away.
        if (_settingsStore.Load().Folders.Count == 0)
        {
            await ShowFoldersDialogAsync();
            return;
        }

        await LoadAsync();
    }

    private async void MenuFolders_Click(object sender, RoutedEventArgs e)
    {
        await ShowFoldersDialogAsync();
    }

    private void MenuExit_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private async Task ShowFoldersDialogAsync()
    {
        var dialog = new FoldersWindow(_settingsStore.Load().Folders) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            try
            {
                _settingsStore.Save(new AppSettings { Folders = dialog.Folders.ToList() });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(
                    $"Impossible d'enregistrer la liste des dossiers :\n{_settingsStore.StoragePath}\n\n{ex.Message}",
                    "Dossiers non enregistrés",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        await LoadAsync();
    }

    /// <summary>Scans the configured folders off the UI thread, showing the loader meanwhile.</summary>
    private async Task LoadAsync()
    {
        var version = ++_loadVersion;
        LoadingOverlay.Visibility = Visibility.Visible;
        MainMenu.IsEnabled = false;
        LoadingCountText.Text = string.Empty;
        EmptyStateText.Visibility = Visibility.Collapsed;

        try
        {
            var folders = _settingsStore.Load().Folders;

            // Progress<T> is created on the UI thread, so reports are marshalled back to it.
            var progress = new Progress<int>(found =>
            {
                if (version == _loadVersion)
                {
                    LoadingCountText.Text = found == 1 ? "1 fichier trouvé" : $"{found} fichiers trouvés";
                }
            });
            var result = await Task.Run(() => ScanFolders(folders, progress));

            if (version != _loadVersion)
            {
                // A newer load superseded this one.
                return;
            }

            ApplyResult(result, folders.Count);
        }
        catch (Exception ex)
        {
            if (version == _loadVersion)
            {
                MessageBox.Show(
                    $"Impossible de charger les séries :\n{ex.Message}",
                    "Chargement impossible",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
        finally
        {
            if (version == _loadVersion)
            {
                LoadingOverlay.Visibility = Visibility.Collapsed;
                MainMenu.IsEnabled = true;
            }
        }
    }

    private void ApplyResult(ScanResult result, int configuredFolderCount)
    {
        _metadataStores = result.Stores;
        foreach (var store in _metadataStores)
        {
            store.SaveFailed += ex => OnMetadataSaveFailed(store, ex);
        }

        _fileEntries = new ObservableCollection<FileEntry>(result.Entries);

        var filterableCollection = new CollectionViewSource { Source = _fileEntries };
        ItemList = filterableCollection.View;
        ItemList.Filter = item => !HasFilter ||
            (SeriesList.SelectedItem is SeriesEntry selectedSeries &&
             ((FileEntry)item).SeriesName == selectedSeries.Name);

        FilesList.ItemsSource = ItemList;
        SeriesList.ItemsSource = result.Series;

        StatusText.Text = result.MissingFolders.Count == 0
            ? string.Empty
            : "Dossier introuvable : " + string.Join(" ; ", result.MissingFolders);

        EmptyStateText.Visibility = configuredFolderCount == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <param name="progress">Receives the running number of video files found (throttled).</param>
    private static ScanResult ScanFolders(IReadOnlyList<string> folders, IProgress<int>? progress = null)
    {
        var stores = new List<MetadataStore>();
        var missing = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var candidates = new List<(string File, MetadataStore Store, DateTime Created)>();

        foreach (var folder in folders)
        {
            if (!Directory.Exists(folder))
            {
                missing.Add(folder);
                continue;
            }

            var store = new MetadataStore(folder);
            stores.Add(store);

            foreach (var file in GetAllFiles(folder))
            {
                // Nested configured folders would otherwise list the same file twice.
                if (seen.Add(file))
                {
                    candidates.Add((file, store, File.GetCreationTime(file)));

                    if (candidates.Count % ProgressInterval == 0)
                    {
                        progress?.Report(candidates.Count);
                    }
                }
            }
        }

        progress?.Report(candidates.Count);

        // Creation times are read once per file, not once per sort comparison.
        var entries = candidates
            .OrderByDescending(candidate => candidate.Created)
            .Take(FileLimit)
            .Select(candidate => new FileEntry(candidate.File, candidate.Store))
            .ToList();

        var series = new SortedDictionary<string, SeriesEntry>();
        foreach (var entry in entries)
        {
            if (!series.TryGetValue(entry.SeriesName, out var seriesEntry))
            {
                seriesEntry = new SeriesEntry(entry.SeriesName);
                series.Add(entry.SeriesName, seriesEntry);
            }

            seriesEntry.RegisterEntry(entry);
        }

        return new ScanResult(stores, entries, series.Values.ToList(), missing);
    }

    private static IEnumerable<string> GetAllFiles(string directory)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            // One unreadable subfolder must not abort the whole scan.
            IgnoreInaccessible = true
        };

        return Directory.EnumerateFiles(directory, "*.*", options)
            .Where(file => VideoExtensions.Contains(Path.GetExtension(file)));
    }

    private void FilesList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (FilesList.SelectedItem is not FileEntry entry)
        {
            return;
        }

        OpenEntry(entry);
    }

    private void FilesList_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        // The focused row is "the episode it's on"; with a multi-selection SelectedItem would be the first one.
        if ((FilesList.CurrentItem ?? FilesList.SelectedItem) is FileEntry entry)
        {
            OpenEntry(entry);
        }

        // Always swallow Enter: the DataGrid default would move the selection to the next row.
        e.Handled = true;
    }

    private void SeriesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ItemList?.Refresh();
    }

    private void BtnRemoveFilter_Click(object sender, RoutedEventArgs e)
    {
        SeriesList.SelectedItem = null;
    }

    private void FilesList_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        var row = ItemsControl.ContainerFromElement(FilesList, e.OriginalSource as DependencyObject) as DataGridRow;
        // Remember the row under the cursor: with a multi-selection it is the one the menu was opened on.
        _contextMenuEntry = row?.Item as FileEntry;
        if (row == null || row.IsSelected)
        {
            // Right-clicking inside an existing selection keeps it, so the menu acts on all selected rows.
            return;
        }

        FilesList.SelectedItems.Clear();
        row.IsSelected = true;
    }

    private void FilesList_RevealInExplorer_Click(object sender, RoutedEventArgs e)
    {
        var entry = _contextMenuEntry ?? FilesList.SelectedItem as FileEntry;
        if (entry is null)
        {
            return;
        }

        var result = entry.RevealInExplorer();
        switch (result.Status)
        {
            case FileActionStatus.FileNotFound:
                MessageBox.Show(
                    $"Le fichier est introuvable :\n{entry.FullPath}",
                    "Fichier introuvable",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                break;
            case FileActionStatus.ExplorerUnavailable:
                MessageBox.Show(
                    $"Impossible d'ouvrir l'Explorateur :\n{result.Detail}",
                    "Explorateur",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                break;
        }
    }

    /// <summary>Opens the entry's file and tells the user when it cannot be opened.</summary>
    private static void OpenEntry(FileEntry entry)
    {
        if (entry.Open().Status == FileActionStatus.NoAssociatedApplication)
        {
            MessageBox.Show(
                $"No application is associated with the file extension for '{entry.FileName}'.",
                "Cannot Open File",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void FilesList_IncreaseViews_Click(object sender, RoutedEventArgs e)
    {
        var selected = FilesList.SelectedItems.OfType<FileEntry>().ToList();
        if (selected.Count == 0)
        {
            return;
        }

        foreach (var group in selected.GroupBy(entry => entry.Store))
        {
            group.Key.RecordViews(group.Select(entry => entry.RelativePath));
        }

        foreach (var entry in selected)
        {
            entry.RefreshMetadata();
        }
    }

    private void FilesList_ResetViews_Click(object sender, RoutedEventArgs e)
    {
        var selected = FilesList.SelectedItems.OfType<FileEntry>().ToList();
        if (selected.Count == 0)
        {
            return;
        }

        foreach (var group in selected.GroupBy(entry => entry.Store))
        {
            group.Key.ResetViews(group.Select(entry => entry.RelativePath));
        }

        foreach (var entry in selected)
        {
            entry.RefreshMetadata();
        }
    }

    private void OnMetadataSaveFailed(MetadataStore store, Exception ex)
    {
        // Report once per session; repeating the dialog on every view would be noise.
        if (_saveFailureReported)
        {
            return;
        }

        _saveFailureReported = true;
        Dispatcher.Invoke(() => MessageBox.Show(
            $"Impossible d'enregistrer le compteur de vues :\n{store.StoragePath}\n\n{ex.Message}",
            "Compteur non enregistré",
            MessageBoxButton.OK,
            MessageBoxImage.Warning));
    }

    /// <summary>Returns the store to export to / import into; asks the user when several folders are configured.</summary>
    private MetadataStore? ChooseStore(string title)
    {
        if (_metadataStores.Count == 0)
        {
            MessageBox.Show(
                "Aucun dossier n'est configuré ou disponible.",
                title,
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return null;
        }

        if (_metadataStores.Count == 1)
        {
            return _metadataStores[0];
        }

        var picker = new FoldersWindow(_metadataStores.Select(store => store.BasePath), title) { Owner = this };
        if (picker.ShowDialog() != true || picker.SelectedFolder is null)
        {
            return null;
        }

        return _metadataStores.FirstOrDefault(store => store.BasePath == picker.SelectedFolder);
    }

    private void MenuExport_Click(object sender, RoutedEventArgs e)
    {
        var store = ChooseStore("Exporter les vues");
        if (store is null)
        {
            return;
        }

        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Exporter les vues",
            Filter = "Fichier JSON (*.json)|*.json",
            FileName = $"lastAdded-vues-{DateTime.Now:yyyy-MM-dd}.json",
            DefaultExt = ".json"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            store.Export(dialog.FileName);
            MessageBox.Show(
                $"Vues exportées :\n{dialog.FileName}",
                "Export terminé",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Échec de l'export :\n{ex.Message}",
                "Export impossible",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void MenuImport_Click(object sender, RoutedEventArgs e)
    {
        var store = ChooseStore("Importer les vues");
        if (store is null)
        {
            return;
        }

        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Importer les vues",
            Filter = "Fichier JSON (*.json)|*.json|Tous les fichiers (*.*)|*.*",
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            var count = store.Import(dialog.FileName);

            foreach (var entry in _fileEntries)
            {
                entry.RefreshMetadata();
            }

            MessageBox.Show(
                count == 0
                    ? "Le fichier ne contient aucune vue."
                    : $"Vues importées : {count}\n\nLes entrées existantes du même fichier ont été remplacées.",
                "Import terminé",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(
                $"Échec de l'import (fichier invalide ou illisible) :\n{ex.Message}",
                "Import impossible",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
