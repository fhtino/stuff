using HCALib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace HttpsCertAlert
{
    public partial class MainWindow : Window
    {
        private Data _data = null!;
        private MainViewModel _viewModel = null!;
        private bool _iconAnimationFlag = false;
        private System.Timers.Timer _checkTimer = null!;
        private System.Windows.Threading.DispatcherTimer _uiTimer = null!;
        private string _sortingColumn = "ValidTo";
        private bool _sortingOrderAsc = true;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Initialize ViewModel
            _viewModel = new MainViewModel();
            this.DataContext = _viewModel;

            // Set version
            _viewModel.Version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "0.0.0.0";
            VersionValue.Text = _viewModel.Version;

            // Load data
            _data = Data.LoadFromFile("data.xml");

            // Setup background check timer
            _checkTimer = new System.Timers.Timer(1000);
            _checkTimer.AutoReset = false;
            _checkTimer.Elapsed += CheckTimer_Elapsed;
            _checkTimer.Start();

            // Setup UI refresh timer (500ms)
            _uiTimer = new System.Windows.Threading.DispatcherTimer();
            _uiTimer.Interval = TimeSpan.FromMilliseconds(500);
            _uiTimer.Tick += UiTimer_Tick;
            _uiTimer.Start();

            // Setup column header sorting
            DataGridChecks.PreviewMouseLeftButtonUp += DataGrid_ColumnHeaderClicked;

            // Initial grid update
            UpdateGrid();
        }

        private async void CheckTimer_Elapsed(object? sender, System.Timers.ElapsedEventArgs e)
        {
            try
            {
                this.Dispatcher.Invoke(() =>
                {
                    _viewModel.StatusText = "Processing...";
                });

                await Engine.Exec(_data);
                _data.Save();

                this.Dispatcher.Invoke(() =>
                {
                    _viewModel.StatusText = "";
                });
            }
            catch (Exception ex)
            {
                this.Dispatcher.Invoke(() =>
                {
                    _viewModel.StatusText = "Error: " + ex.Message;
                });
            }
            finally
            {
                var timer = (sender as System.Timers.Timer);
                if (timer != null)
                {
                    timer.Interval = 1 * 60 * 1000; // 1 minute
                    timer.Start();
                }
            }
        }

        private void UiTimer_Tick(object? sender, EventArgs e)
        {
            if (AutoRefreshCheckbox.IsChecked == true)
            {
                UpdateGrid();
            }

            // Animate tray icon
            _iconAnimationFlag = !_iconAnimationFlag;
            UpdateTrayIcon();
        }

        private void UpdateTrayIcon()
        {
            if (_data?.CheckList == null || _data.CheckList.Count == 0)
            {
                TaskbarIcon.IconSource = new BitmapImage(new Uri("pack://application:,,,/Resources/lock_blue.ico"));
                return;
            }

            if (_iconAnimationFlag)
            {
                var maxStatus = _data.CheckList.Max(x => x.Status);

                switch (maxStatus)
                {
                    case Status.UNKNOWN:
                        TaskbarIcon.IconSource = new BitmapImage(new Uri("pack://application:,,,/Resources/lock_blue.ico"));
                        break;
                    case Status.OK:
                        TaskbarIcon.IconSource = new BitmapImage(new Uri("pack://application:,,,/Resources/lock_green.ico"));
                        break;
                    case Status.EXPIRING:
                        TaskbarIcon.IconSource = new BitmapImage(new Uri("pack://application:,,,/Resources/lock_blue.ico"));
                        break;
                    case Status.EXPIRED:
                        TaskbarIcon.IconSource = new BitmapImage(new Uri("pack://application:,,,/Resources/lock_red.ico"));
                        break;
                    case Status.ERROR:
                        TaskbarIcon.IconSource = new BitmapImage(new Uri("pack://application:,,,/Resources/lock_red.ico"));
                        break;
                    case Status.OLD_DATA:
                        TaskbarIcon.IconSource = new BitmapImage(new Uri("pack://application:,,,/Resources/lock_blue.ico"));
                        break;
                }
            }
            else
            {
                TaskbarIcon.IconSource = new BitmapImage(new Uri("pack://application:,,,/Resources/lock_green.ico"));
            }
        }

        private void UpdateGrid()
        {
            if (_data?.CheckList == null)
                return;

            var checks = _data.CheckList
                .Select(x => new CheckViewModel(x))
                .ToList();

            // Apply sorting
            IEnumerable<CheckViewModel> sorted = checks;
            if (_sortingColumn == "Group")
                sorted = _sortingOrderAsc ? checks.OrderBy(x => x.Group) : checks.OrderByDescending(x => x.Group);
            else if (_sortingColumn == "URL")
                sorted = _sortingOrderAsc ? checks.OrderBy(x => x.URL) : checks.OrderByDescending(x => x.URL);
            else if (_sortingColumn == "Status")
                sorted = _sortingOrderAsc ? checks.OrderBy(x => x.Status) : checks.OrderByDescending(x => x.Status);
            else if (_sortingColumn == "ExpirationDays")
                sorted = _sortingOrderAsc ? checks.OrderBy(x => x.ExpirationDays) : checks.OrderByDescending(x => x.ExpirationDays);
            else if (_sortingColumn == "ValidTo")
                sorted = _sortingOrderAsc ? checks.OrderBy(x => x.ValidTo) : checks.OrderByDescending(x => x.ValidTo);
            else if (_sortingColumn == "LastCheck")
                sorted = _sortingOrderAsc ? checks.OrderBy(x => x.LastCheck) : checks.OrderByDescending(x => x.LastCheck);
            else if (_sortingColumn == "LastError")
                sorted = _sortingOrderAsc ? checks.OrderBy(x => x.LastError) : checks.OrderByDescending(x => x.LastError);

            _viewModel.Checks.Clear();
            foreach (var check in sorted)
            {
                _viewModel.Checks.Add(check);
            }
        }

        private void DataGrid_ColumnHeaderClicked(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is DataGridColumnHeader header)
            {
                string headerName = header.Content.ToString() ?? "";
                
                // Map header names to property names
                string newColumnName = headerName switch
                {
                    "Group" => "Group",
                    "URL" => "URL",
                    "Status" => "Status",
                    "Expiration Days" => "ExpirationDays",
                    "Valid To" => "ValidTo",
                    "Last Check" => "LastCheck",
                    "Last Error" => "LastError",
                    _ => "ValidTo"
                };

                if (newColumnName == _sortingColumn)
                {
                    _sortingOrderAsc = !_sortingOrderAsc;
                }

                _sortingColumn = newColumnName;
                UpdateGrid();
            }
        }

        private void Window_StateChanged(object sender, EventArgs e)
        {
            if (this.WindowState == WindowState.Minimized)
            {
                this.Hide();
                this.ShowInTaskbar = false;
            }
        }

        private void TaskbarIcon_TrayMouseDoubleClick(object sender, RoutedEventArgs e)
        {
            this.Show();
            this.WindowState = WindowState.Normal;
            this.ShowInTaskbar = true;
            this.Activate();
        }

        private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            // Could be used for editing if needed
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _checkTimer?.Stop();
            _uiTimer?.Stop();
        }
    }
}
