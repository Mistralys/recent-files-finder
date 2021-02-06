using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace WpfApp1
{


    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        protected ICollectionView ItemList;

        public MainWindow()
        {
            InitializeComponent();

            var path = AppDomain.CurrentDomain.BaseDirectory + @"\Series";

            if (!Directory.Exists(path))
            { 
                path = AppDomain.CurrentDomain.BaseDirectory;
            }

            var files = GetAllFiles(path);
            Debug.Print("Path: {0}", path);

            var FileEntries = new ObservableCollection<FileEntry>();

            var limit = 1000;
            var count = 0;
            var series = new SortedDictionary<string, SeriesEntry>();
            foreach (var file in files) {
                if (count >= limit) {
                    break;
                }

                var entry = new FileEntry(file);
                FileEntries.Add(entry);

                if (!series.ContainsKey(entry.SeriesName)) {
                    series.Add(entry.SeriesName, new SeriesEntry(entry.SeriesName));
                }

                series[entry.SeriesName].RegisterEntry(entry);

                count++;
            }

            var filterableCollection = new CollectionViewSource() { Source = FileEntries };

            ItemList = filterableCollection.View;

            var seriesFilter = new Predicate<object>(
                item => !HasFilter || 
                (
                    SeriesList.SelectedItem != null 
                    &&
                    ((FileEntry)item).SeriesName == ((SeriesEntry)SeriesList.SelectedItem).Name
                )
            );

            ItemList.Filter = seriesFilter;

            var seriesFlat = new List<SeriesEntry>();
            foreach (var kvp in series) {
                seriesFlat.Add(kvp.Value);
            }

            FilesList.ItemsSource = ItemList;
            SeriesList.ItemsSource = seriesFlat;
        }

        public bool HasFilter {
            get {
                if (SeriesList.SelectedItem != null) {
                    return true;
                }
                
                return false;
            }
        }

        public List<String> GetAllFiles(String directory)
        {
            if (!Directory.Exists(directory)) {
                return new List<string>();
            }

            var files = Directory.GetFiles(directory, "*.*", SearchOption.AllDirectories).ToList();

            files.Sort((a, b) => (
                File.GetCreationTime(a).CompareTo(File.GetCreationTime(b)) * -1
            ));

            return files;
        }

        private void FilesList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (FilesList.SelectedItem == null) {
                return;
            }

            var entry = FilesList.SelectedItem as FileEntry;
            entry.Open();
        }

        private void FilterSeries_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ItemList.Refresh();
        }

        private void SeriesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ItemList.Refresh();
        }

        private void BtnRemoveFilter_Click(object sender, RoutedEventArgs e)
        {
            SeriesList.SelectedItem = null;
        }
    }

    public class SeriesEntry
    {
        protected string name;

        public SeriesEntry(string name)
        {
            this.name = name;
        }

        public string Name {
            get {
                return name;
            }
        }

        protected List<FileEntry> entries = new List<FileEntry>();

        public void RegisterEntry(FileEntry entry)
        {
            this.entries.Add(entry);
        }

        public List<FileEntry> Entries {
            get {
                return entries;
            }
        }
    }

    public class FileEntry
    {
        public string FileName {
            get {
                return System.IO.Path.GetFileName(file);
            }
        }

        public string SeriesName {
            get {
                return seriesName;
            }
        }

        public string Episode {
            get {
                return string.Format("S{0:D2}E{1:D2}", season, episode);
            }
        }

        public DateTime CreationTime {
            get {
                return File.GetCreationTime(file);
            }
        }

        public string FullPath {
            get {
                return file;
            }
        }

        private string file;

        public FileEntry(string file)
        {
            this.file = file;

            Parse();
        }

        protected string seriesName = "UNKNOWN";
        protected int season = 0;
        protected int episode = 0;

        protected void Parse()
        {
            var folder = System.IO.Path.GetDirectoryName(file);
            seriesName = Directory.GetParent(folder).Name;

            string resultString = null;
            Regex regexObj = new Regex("S[0-9]{1,2}E[0-9]{1,2}", RegexOptions.IgnoreCase);
            resultString = regexObj.Match(FileName).Value;

            if (resultString != "")
            {
                season = Convert.ToInt16(resultString.Substring(1,2));
                episode = Convert.ToInt16(resultString.Substring(4,2));
            }
            else
            {
                Regex regexShort = new Regex(@"\.[0-9]{3}\.", RegexOptions.IgnoreCase);
                resultString = regexShort.Match(FileName).Value;

                if (resultString != "")
                {
                    season = Convert.ToInt16(resultString.Substring(1, 1));
                    episode = Convert.ToInt16(resultString.Substring(2, 2));
                }
            }
        }

        public void Open()
        {
            System.Diagnostics.Process.Start(FullPath);
        }
    }
}
