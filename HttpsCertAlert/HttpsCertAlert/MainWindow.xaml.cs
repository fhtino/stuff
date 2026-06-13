using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media.Imaging;
using HCALib;

namespace HttpsCertAlert
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private Data _data;
        private MainViewModel _viewModel;
        private readonly System.Timers.Timer _backgroundTimer = new System.Timers.Timer();
        private readonly System.Windows.Threading.DispatcherTimer _uiTimer = new System.Windows.Threading.DispatcherTimer();
        private bool _isChecking = false;
        private bool _animState = false;
        private bool _allowExit = false;

        public MainWindow()
        {
            InitializeComponent();

            _viewModel = new MainViewModel
            {
                VersionText = "v1.0.0"
            };
            this.DataContext = _viewModel;

            _viewModel.PropertyChanged += ViewModel_PropertyChanged;

            LoadData();

            // Background check timer (runs Engine.Exec every 10 seconds)
            _backgroundTimer.Interval = 10000;
            _backgroundTimer.Elapsed += BackgroundTimer_Elapsed;
            _backgroundTimer.Start();

            // UI Refresh/Animation timer (runs every 1 second)
            _uiTimer.Interval = TimeSpan.FromSeconds(1);
            _uiTimer.Tick += UiTimer_Tick;
            _uiTimer.Start();

            // Run initial check
            TriggerBackgroundCheck();
        }

        private void LoadData()
        {
            try
            {
                _data = Data.LoadFromFile("data.xml");
                _viewModel.ContinuousCheck = _data.ContinuousCheck;
                RefreshChecksList();
                UpdateTrayIcon();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading data.xml: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                _data = new Data { CheckList = new List<HttpsCheck>() };
            }
        }

        private void ViewModel_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainViewModel.ContinuousCheck))
            {
                if (_data != null)
                {
                    _data.ContinuousCheck = _viewModel.ContinuousCheck;
                    _data.Save();
                }
            }
        }

        private void RefreshChecksList()
        {
            if (_data == null) return;

            var viewModels = _data.CheckList.Select(c => new CheckViewModel(c)).ToList();
            _viewModel.Checks = new ObservableCollection<CheckViewModel>(viewModels);

            _viewModel.StatusText = $"Last updated: {DateTime.Now:yyyy-MM-dd HH:mm:ss} | Active checks: {_data.CheckList.Count(c => c.Active)} / {_data.CheckList.Count}";
        }

        private void UpdateTrayIcon()
        {
            try
            {
                if (_isChecking)
                {
                    _animState = !_animState;
                    MyNotifyIcon.IconSource = _animState 
                        ? new BitmapImage(new Uri("pack://application:,,,/Resources/world_blue.ico"))
                        : new BitmapImage(new Uri("pack://application:,,,/Resources/lock_blue.ico"));
                    return;
                }

                if (_data == null || _data.CheckList == null || _data.CheckList.Count == 0)
                {
                    MyNotifyIcon.IconSource = new BitmapImage(new Uri("pack://application:,,,/Resources/world_blue.ico"));
                    return;
                }

                var activeChecks = _data.CheckList.Where(c => c.Active).ToList();
                if (activeChecks.Count == 0)
                {
                    MyNotifyIcon.IconSource = new BitmapImage(new Uri("pack://application:,,,/Resources/world_blue.ico"));
                    return;
                }

                // Determine worst status by looking at active checks
                var maxStatus = activeChecks.Max(x => x.Status);
                string iconName;
                switch (maxStatus)
                {
                    case Status.OLD_DATA:
                        iconName = "world_blue.ico";
                        break;
                    case Status.ERROR:
                    case Status.EXPIRED:
                        iconName = "lock_red.ico";
                        break;
                    case Status.EXPIRING:
                        iconName = "lock_blue.ico";
                        break;
                    case Status.OK:
                        iconName = "lock_green.ico";
                        break;
                    default:
                        iconName = "world_blue.ico";
                        break;
                }

                MyNotifyIcon.IconSource = new BitmapImage(new Uri($"pack://application:,,,/Resources/{iconName}"));
                
                // Update Window Icon too so they match
                this.Icon = MyNotifyIcon.IconSource;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to update tray icon: {ex.Message}");
            }
        }

        private void BackgroundTimer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            TriggerBackgroundCheck();
        }

        private async void TriggerBackgroundCheck()
        {
            if (_isChecking) return;
            _isChecking = true;

            try
            {
                await Task.Run(async () =>
                {
                    await Engine.Exec(_data);
                });

                _data.Save();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error running checks: {ex.Message}");
            }
            finally
            {
                _isChecking = false;

                Dispatcher.Invoke(() =>
                {
                    RefreshChecksList();
                    UpdateTrayIcon();
                });
            }
        }

        private void UiTimer_Tick(object sender, EventArgs e)
        {
            UpdateTrayIcon();
        }

        private void Hyperlink_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Hyperlink link && link.DataContext is CheckViewModel checkVM)
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = checkVM.Url,
                        UseShellExecute = true
                    });
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to open URL: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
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

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (!_allowExit)
            {
                e.Cancel = true;
                this.Hide();
                this.ShowInTaskbar = false;
            }
            else
            {
                MyNotifyIcon.Dispose();
            }
        }

        private void ShowAndActivate()
        {
            this.Show();
            this.ShowInTaskbar = true;
            this.WindowState = WindowState.Normal;
            this.Activate();
        }

        private void MenuShow_Click(object sender, RoutedEventArgs e)
        {
            ShowAndActivate();
        }

        private void MenuHide_Click(object sender, RoutedEventArgs e)
        {
            this.Hide();
            this.ShowInTaskbar = false;
        }

        private void MenuExit_Click(object sender, RoutedEventArgs e)
        {
            _allowExit = true;
            this.Close();
        }

        private void MyNotifyIcon_TrayMouseDoubleClick(object sender, RoutedEventArgs e)
        {
            ShowAndActivate();
        }
    }
}