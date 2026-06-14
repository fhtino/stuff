using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using HCALib;
using Hardcodet.Wpf.TaskbarNotification;

namespace HttpsCertAlert
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel = new MainViewModel();

        private Data _data;
        private bool _iconAnimationFlag;
        private Timer _checkTimer;
        private DispatcherTimer _uiTimer;
        private TaskbarIcon _trayIcon;
        private string _sortingColumn = nameof(CheckViewModel.ValidTo);
        private bool _sortingOrderAsc = true;

        private readonly ImageSource _lockBlueIcon = new BitmapImage(new Uri("pack://application:,,,/Resources/lock_blue.ico", UriKind.Absolute));
        private readonly ImageSource _lockGreenIcon = new BitmapImage(new Uri("pack://application:,,,/Resources/lock_green.ico", UriKind.Absolute));
        private readonly ImageSource _lockRedIcon = new BitmapImage(new Uri("pack://application:,,,/Resources/lock_red.ico", UriKind.Absolute));

        public MainWindow()
        {
            InitializeComponent();
            DataContext = _viewModel;

            Loaded += MainWindow_Loaded;
            Closed += MainWindow_Closed;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _trayIcon = (TaskbarIcon)FindResource("TrayIcon");
            _trayIcon.IconSource = _lockBlueIcon;

            _viewModel.Version = Assembly.GetExecutingAssembly().GetName().Version != null
                ? Assembly.GetExecutingAssembly().GetName().Version.ToString()
                : "unknown";

            _data = Data.LoadFromFile("data.xml");

            _checkTimer = new Timer(1000);
            _checkTimer.AutoReset = false;
            _checkTimer.Elapsed += CheckTimerElapsed;
            _checkTimer.Start();

            _uiTimer = new DispatcherTimer();
            _uiTimer.Interval = TimeSpan.FromSeconds(1);
            _uiTimer.Tick += UiTimer_Tick;
            _uiTimer.Start();

            UpdateGrid();
        }

        private async void CheckTimerElapsed(object sender, ElapsedEventArgs e)
        {
            try
            {
                await Dispatcher.InvokeAsync(() => _viewModel.StatusText = "Processing...");
                await Engine.Exec(_data);
                _data.Save();
                await Dispatcher.InvokeAsync(() => _viewModel.StatusText = string.Empty);
            }
            finally
            {
                var timer = sender as Timer;
                if (timer != null)
                {
                    timer.Interval = 60 * 1000;
                    timer.Start();
                }
            }
        }

        private void UiTimer_Tick(object sender, EventArgs e)
        {
            if (AutoRefreshCheckBox.IsChecked == true)
            {
                UpdateGrid();
            }

            _iconAnimationFlag = !_iconAnimationFlag;

            if (_iconAnimationFlag)
            {
                var maxStatus = _data.CheckList.Count > 0 ? _data.CheckList.Max(x => x.Status) : Status.UNKNOWN;
                _trayIcon.IconSource = GetIconByStatus(maxStatus);
            }
            else
            {
                _trayIcon.IconSource = _lockGreenIcon;
            }
        }

        private ImageSource GetIconByStatus(Status status)
        {
            switch (status)
            {
                case Status.OK:
                    return _lockGreenIcon;
                case Status.EXPIRED:
                case Status.ERROR:
                    return _lockRedIcon;
                case Status.UNKNOWN:
                case Status.EXPIRING:
                case Status.OLD_DATA:
                default:
                    return _lockBlueIcon;
            }
        }

        private void UpdateGrid()
        {
            var checks = _data.CheckList
                .Select(x => new CheckViewModel(x));

            IEnumerable<CheckViewModel> ordered = _sortingOrderAsc
                ? checks.OrderBy(GetSortValue)
                : checks.OrderByDescending(GetSortValue);

            _viewModel.ReplaceChecks(ordered.ToList());
        }

        private object GetSortValue(CheckViewModel check)
        {
            switch (_sortingColumn)
            {
                case nameof(CheckViewModel.Group):
                    return check.Group;
                case nameof(CheckViewModel.URL):
                    return check.URL;
                case nameof(CheckViewModel.Status):
                    return check.Status;
                case nameof(CheckViewModel.ExpirationDays):
                    return check.ExpirationDays;
                case nameof(CheckViewModel.LastCheck):
                    return check.LastCheck;
                case nameof(CheckViewModel.LastError):
                    return check.LastError;
                case nameof(CheckViewModel.ValidTo):
                default:
                    return check.ValidTo;
            }
        }

        private void ChecksGrid_Sorting(object sender, DataGridSortingEventArgs e)
        {
            var newColumnName = e.Column.SortMemberPath;
            if (string.IsNullOrEmpty(newColumnName))
            {
                return;
            }

            if (newColumnName == _sortingColumn)
            {
                _sortingOrderAsc = !_sortingOrderAsc;
            }
            else
            {
                _sortingColumn = newColumnName;
                _sortingOrderAsc = true;
            }

            UpdateGrid();
            e.Handled = true;
        }

        private void MainWindow_StateChanged(object sender, EventArgs e)
        {
            if (WindowState == WindowState.Minimized)
            {
                ShowInTaskbar = false;
                Hide();
            }
        }

        private void TaskbarIcon_TrayLeftMouseUp(object sender, RoutedEventArgs e)
        {
            Show();
            WindowState = WindowState.Normal;
            ShowInTaskbar = true;
            Activate();
        }

        private void WebsiteHyperlink_Click(object sender, RoutedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://github.com/fhtino/stuff") { UseShellExecute = true });
        }

        private void MainWindow_Closed(object sender, EventArgs e)
        {
            if (_uiTimer != null)
            {
                _uiTimer.Stop();
            }

            if (_checkTimer != null)
            {
                _checkTimer.Stop();
                _checkTimer.Dispose();
            }

            if (_trayIcon != null)
            {
                _trayIcon.Dispose();
            }
        }
    }
}
