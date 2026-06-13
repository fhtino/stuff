using HCALib;
using System.Reflection;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace HttpsCertAlert
{
    public partial class MainWindow : Window
    {
        private readonly Data _data;
        private readonly MainViewModel _viewModel = new();
        private readonly DispatcherTimer _uiTimer = new(DispatcherPriority.Normal);
        private readonly System.Timers.Timer _checkTimer = new(1000);
        private bool _iconAnimationFlag;

        public MainWindow()
        {
            InitializeComponent();
            DataContext = _viewModel;
            _data = Data.LoadFromFile("data.xml");
            _viewModel.Version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "0.0.0.0";
            _viewModel.StatusText = "Ready";
            _checkTimer.AutoReset = false;
            _checkTimer.Elapsed += CheckTimer_Elapsed;
            _uiTimer.Interval = TimeSpan.FromSeconds(1);
            _uiTimer.Tick += UiTimer_Tick;
        }

        private async void CheckTimer_Elapsed(object? sender, System.Timers.ElapsedEventArgs e)
        {
            try
            {
                _viewModel.StatusText = "Processing...";
                await Engine.Exec(_data);
                _data.Save();
                _viewModel.StatusText = string.Empty;
                RefreshChecks();
            }
            finally
            {
                _checkTimer.Interval = TimeSpan.FromMinutes(1).TotalMilliseconds;
                _checkTimer.Start();
            }
        }

        private void UiTimer_Tick(object? sender, EventArgs e)
        {
            if (AutoRefreshCheckBox.IsChecked == true)
            {
                RefreshChecks();
            }

            _iconAnimationFlag = !_iconAnimationFlag;
            var worstStatus = _data.CheckList.Count > 0 ? _data.CheckList.Max(x => x.Status) : Status.UNKNOWN;
            var iconUri = _iconAnimationFlag && worstStatus is not Status.OK and not Status.UNKNOWN
                ? new Uri("pack://application:,,,/Resources/lock_red.ico")
                : new Uri("pack://application:,,,/Resources/lock_green.ico");
            TrayIcon.IconSource = new BitmapImage(iconUri);
        }

        private void RefreshChecks()
        {
            _viewModel.Checks.Clear();
            foreach (var item in _data.CheckList.OrderBy(x => x.ValidToDT).Select(x => new CheckViewModel(x)))
            {
                _viewModel.Checks.Add(item);
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _uiTimer.Start();
            _checkTimer.Start();
        }

        private void Window_StateChanged(object sender, EventArgs e)
        {
            if (WindowState == WindowState.Minimized)
            {
                ShowInTaskbar = false;
                TrayIcon.Visibility = Visibility.Visible;
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _checkTimer.Stop();
            _uiTimer.Stop();
        }

        private void TrayIcon_TrayMouseDoubleClick(object sender, RoutedEventArgs e)
        {
            ShowInTaskbar = true;
            WindowState = WindowState.Normal;
            Activate();
        }
    }
}
