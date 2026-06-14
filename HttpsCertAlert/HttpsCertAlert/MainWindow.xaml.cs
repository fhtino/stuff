using HCALib;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Navigation;

namespace HttpsCertAlert
{
    public partial class MainWindow : Window
    {
        private readonly Data _data;
        private readonly MainViewModel _viewModel = new();
        private readonly System.Timers.Timer _checkTimer;
        private readonly System.Windows.Threading.DispatcherTimer _uiTimer;
        private bool _iconAnimationFlag;

        public MainWindow()
        {
            InitializeComponent();
            DataContext = _viewModel;

            _data = Data.LoadFromFile("data.xml");
            _viewModel.Version = typeof(App).Assembly.GetName().Version?.ToString() ?? "1.0.0.0";
            RefreshChecks();

            _checkTimer = new System.Timers.Timer(1000)
            {
                AutoReset = false
            };
            _checkTimer.Elapsed += async (_, _) => await CheckTimer_Elapsed();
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
                RefreshChecks();
            }
            finally
            {
                _checkTimer.Interval = TimeSpan.FromMinutes(1).TotalMilliseconds;
                _checkTimer.Start();
            }
        }

        private void RefreshChecks()
        {
            _viewModel.Checks.Clear();
            foreach (var item in _data.CheckList.OrderBy(x => x.ValidToDT))
            {
                _viewModel.Checks.Add(new CheckViewModel(item));
            }
        }

        private void UiTimer_Tick(object? sender, EventArgs e)
        {
            if (AutoRefreshCheckBox.IsChecked == true)
            {
                RefreshChecks();
            }

            _iconAnimationFlag = !_iconAnimationFlag;
            var highestStatus = _data.CheckList.Count > 0 ? _data.CheckList.Max(x => x.Status) : Status.UNKNOWN;
            TaskbarIcon.IconSource = _iconAnimationFlag
                ? highestStatus switch
                {
                    Status.OK => new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Resources/lock_green.ico")),
                    Status.EXPIRING => new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Resources/lock_blue.ico")),
                    Status.EXPIRED => new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Resources/lock_red.ico")),
                    Status.ERROR => new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Resources/lock_red.ico")),
                    _ => new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Resources/lock_blue.ico"))
                }
                : new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Resources/lock_green.ico"));
        }

        private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            e.Handled = true;
        }

        private void TaskbarIcon_TrayMouseDoubleClick(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Normal;
            ShowInTaskbar = true;
            Activate();
        }

        protected override void OnStateChanged(EventArgs e)
        {
            base.OnStateChanged(e);
            if (WindowState == WindowState.Minimized)
            {
                ShowInTaskbar = false;
            }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            _checkTimer.Stop();
            _uiTimer.Stop();
            base.OnClosing(e);
        }
    }
}
