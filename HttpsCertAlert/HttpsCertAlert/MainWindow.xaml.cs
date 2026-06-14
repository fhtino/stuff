using HCALib;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using System.Windows.Threading;

namespace HttpsCertAlert
{
    public partial class MainWindow : Window
    {
        private MainViewModel _viewModel;
        private Data? _data;
        private bool _iconAnimationFlag = false;
        private System.Timers.Timer? _checkTimer;
        private DispatcherTimer? _uiRefreshTimer;

        public MainWindow()
        {
            InitializeComponent();
            _viewModel = new MainViewModel();
            this.DataContext = _viewModel;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Set version
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            _viewModel.Version = version?.ToString() ?? "Unknown";

            // Load data from XML
            _data = Data.LoadFromFile("data.xml");
            _viewModel.UpdateChecks(_data);

            // Start background check timer (1 second initially for first check)
            _checkTimer = new System.Timers.Timer(1000);
            _checkTimer.AutoReset = false;
            _checkTimer.Elapsed += CheckTimer_Elapsed;
            _checkTimer.Start();

            // Start UI refresh timer
            _uiRefreshTimer = new DispatcherTimer();
            _uiRefreshTimer.Interval = TimeSpan.FromMilliseconds(500);
            _uiRefreshTimer.Tick += UIRefreshTimer_Tick;
            _uiRefreshTimer.Start();

            // Handle minimize to tray
            this.StateChanged += MainWindow_StateChanged;
        }

        private async void CheckTimer_Elapsed(object? sender, System.Timers.ElapsedEventArgs e)
        {
            if (_data == null) return;

            try
            {
                Dispatcher.Invoke(() =>
                {
                    _viewModel.StatusText = "Processing...";
                });

                await Engine.Exec(_data);
                _data.Save();

                Dispatcher.Invoke(() =>
                {
                    _viewModel.StatusText = "";
                    _viewModel.UpdateChecks(_data);
                });
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    _viewModel.StatusText = $"Error: {ex.Message}";
                });
            }
            finally
            {
                if (sender is System.Timers.Timer timer)
                {
                    timer.Interval = 1 * 60 * 1000; // 1 minute
                    timer.Start();
                }
            }
        }

        private void UIRefreshTimer_Tick(object? sender, EventArgs e)
        {
            if (_data == null) return;

            if (CheckBoxAutoRefresh.IsChecked == true)
            {
                _viewModel.UpdateChecks(_data);
            }

            // Icon animation: toggle between status icon and green icon
            _iconAnimationFlag = !_iconAnimationFlag;

            var maxStatus = _data.CheckList.Count > 0 
                ? _data.CheckList.Max(x => x.Status)
                : Status.UNKNOWN;

            if (_iconAnimationFlag)
            {
                switch (maxStatus)
                {
                    case Status.UNKNOWN:
                        TaskbarIcon.IconSource = (System.Windows.Media.ImageSource)Application.Current.Resources["IconLockBlue"];
                        break;
                    case Status.OK:
                        TaskbarIcon.IconSource = (System.Windows.Media.ImageSource)Application.Current.Resources["IconLockGreen"];
                        break;
                    case Status.EXPIRING:
                        TaskbarIcon.IconSource = (System.Windows.Media.ImageSource)Application.Current.Resources["IconLockBlue"];
                        break;
                    case Status.EXPIRED:
                        TaskbarIcon.IconSource = (System.Windows.Media.ImageSource)Application.Current.Resources["IconLockRed"];
                        break;
                    case Status.ERROR:
                        TaskbarIcon.IconSource = (System.Windows.Media.ImageSource)Application.Current.Resources["IconLockRed"];
                        break;
                    case Status.OLD_DATA:
                        TaskbarIcon.IconSource = (System.Windows.Media.ImageSource)Application.Current.Resources["IconLockBlue"];
                        break;
                }
            }
            else
            {
                TaskbarIcon.IconSource = (System.Windows.Media.ImageSource)Application.Current.Resources["IconLockGreen"];
            }
        }

        private void MainWindow_StateChanged(object? sender, EventArgs e)
        {
            if (this.WindowState == WindowState.Minimized)
            {
                this.ShowInTaskbar = false;
                this.Hide();
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            _checkTimer?.Dispose();
            _uiRefreshTimer?.Stop();
            base.OnClosed(e);
        }

        private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = e.Uri.AbsoluteUri,
                    UseShellExecute = true
                });
                e.Handled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to open URL: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
