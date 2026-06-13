using HCALib;
using System;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using System.Windows.Threading;

namespace HttpsCertAlert
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel = new MainViewModel();
        private Data _data;
        private System.Timers.Timer _checkTimer;
        private readonly DispatcherTimer _updateGuiTimer = new DispatcherTimer();
        private bool _iconAnimationFlag;

        public MainWindow()
        {
            InitializeComponent();
            DataContext = _viewModel;
            _viewModel.RestoreWindowRequested += RestoreFromTray;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _viewModel.Version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? string.Empty;
            _data = Data.LoadFromFile("data.xml");
            _viewModel.SetChecks(_data.CheckList);

            _checkTimer = new System.Timers.Timer(1000)
            {
                AutoReset = false
            };
            _checkTimer.Elapsed += CheckTimer_Elapsed;
            _checkTimer.Start();

            _updateGuiTimer.Interval = TimeSpan.FromSeconds(1);
            _updateGuiTimer.Tick += UpdateGuiTimer_Tick;
            _updateGuiTimer.Start();

            UpdateTrayIcon();
            _viewModel.RefreshChecks();
        }

        private async void CheckTimer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            try
            {
                await Dispatcher.InvokeAsync(() => _viewModel.StatusText = "Processing...");

                await Engine.Exec(_data);
                _data.Save();
            }
            finally
            {
                await Dispatcher.InvokeAsync(() => _viewModel.StatusText = string.Empty);

                var timer = (System.Timers.Timer)sender;
                timer.Interval = TimeSpan.FromMinutes(1).TotalMilliseconds;
                timer.Start();
            }
        }

        private void UpdateGuiTimer_Tick(object sender, EventArgs e)
        {
            if (_viewModel.AutoRefresh)
            {
                _viewModel.RefreshChecks();
            }

            _iconAnimationFlag = !_iconAnimationFlag;
            UpdateTrayIcon();
        }

        private void UpdateTrayIcon()
        {
            var maxStatus = Status.UNKNOWN;

            if (_data?.CheckList != null)
            {
                foreach (var check in _data.CheckList)
                {
                    if (check.Status > maxStatus)
                    {
                        maxStatus = check.Status;
                    }
                }
            }

            _viewModel.UpdateTrayIcon(maxStatus, _iconAnimationFlag);
        }

        private void DataGrid_Sorting(object sender, DataGridSortingEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(e.Column.SortMemberPath))
            {
                return;
            }

            e.Handled = true;
            _viewModel.ApplySort(e.Column.SortMemberPath);

            foreach (var column in ChecksGrid.Columns)
            {
                column.SortDirection = null;
            }

            e.Column.SortDirection = _viewModel.SortDirection == System.ComponentModel.ListSortDirection.Ascending
                ? System.ComponentModel.ListSortDirection.Ascending
                : System.ComponentModel.ListSortDirection.Descending;
        }

        private void Window_StateChanged(object sender, EventArgs e)
        {
            if (WindowState == WindowState.Minimized)
            {
                ShowInTaskbar = false;
                Hide();
            }
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            _viewModel.RestoreWindowRequested -= RestoreFromTray;
            TrayIcon.Dispose();
            _checkTimer?.Dispose();
        }

        private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri)
            {
                UseShellExecute = true
            });

            e.Handled = true;
        }

        private void RestoreFromTray()
        {
            Show();
            WindowState = WindowState.Normal;
            ShowInTaskbar = true;
            Activate();
        }
    }
}