using HCALib;
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;

namespace HttpsCertAlert
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel = new();
        private Data _data;
        private System.Timers.Timer _checkTimer;
        private System.Windows.Threading.DispatcherTimer _uiTimer;
        private bool _iconAnimationFlag;
        private string _sortingColumn = "ValidTo";
        private bool _sortingOrderAsc = true;

        public MainWindow()
        {
            InitializeComponent();
            DataContext = _viewModel;
            VersionTextBlock.Text = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? string.Empty;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _data = Data.LoadFromFile("data.xml");
            _checkTimer = new System.Timers.Timer(1000)
            {
                AutoReset = false
            };
            _checkTimer.Elapsed += async (s, args) => await CheckTimer_Elapsed();
            _checkTimer.Start();

            _uiTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _uiTimer.Tick += UiTimer_Tick;
            _uiTimer.Start();
        }

        private async Task CheckTimer_Elapsed()
        {
            try
            {
                _viewModel.StatusText = "Processing...";
                await Engine.Exec(_data);
                _data.Save();
                RefreshGrid();
            }
            finally
            {
                _checkTimer.Interval = 60 * 1000;
                _checkTimer.Start();
                _viewModel.StatusText = string.Empty;
            }
        }

        private void UiTimer_Tick(object sender, EventArgs e)
        {
            if (AutoRefreshCheckBox.IsChecked == true)
            {
                RefreshGrid();
            }

            _iconAnimationFlag = !_iconAnimationFlag;
            var worstStatus = _data?.CheckList.Max(x => x.Status) ?? Status.UNKNOWN;
            var iconUri = _iconAnimationFlag
                ? (worstStatus == Status.EXPIRED || worstStatus == Status.ERROR
                    ? "pack://application:,,,/Resources/lock_red.ico"
                    : "pack://application:,,,/Resources/lock_blue.ico")
                : "pack://application:,,,/Resources/lock_green.ico";
            TrayIcon.IconSource = new BitmapImage(new Uri(iconUri, UriKind.Absolute));
        }

        private void RefreshGrid()
        {
            var items = _data.CheckList
                .Select(x => new CheckViewModel(x))
                .OrderBy(x => typeof(CheckViewModel).GetProperty(_sortingColumn)?.GetValue(x, null))
                .ToList();

            if (!_sortingOrderAsc)
            {
                items.Reverse();
            }

            _viewModel.Checks.Clear();
            foreach (var item in items)
            {
                _viewModel.Checks.Add(item);
            }
        }

        private void DataGrid_Sorting(object sender, DataGridSortingEventArgs e)
        {
            var columnName = e.Column.SortMemberPath ?? e.Column.Header?.ToString();
            if (columnName == _sortingColumn)
            {
                _sortingOrderAsc = !_sortingOrderAsc;
            }
            _sortingColumn = columnName;
            RefreshGrid();
            e.Handled = true;
        }

        private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            e.Handled = true;
        }

        private void Window_StateChanged(object sender, EventArgs e)
        {
            if (WindowState == WindowState.Minimized)
            {
                ShowInTaskbar = false;
            }
            else
            {
                ShowInTaskbar = true;
            }
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            _checkTimer?.Stop();
            _uiTimer?.Stop();
        }
    }
}
