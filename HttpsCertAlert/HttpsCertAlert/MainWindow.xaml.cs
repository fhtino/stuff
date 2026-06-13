using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Hardcodet.Wpf.TaskbarNotification;
using HCALib;

namespace HttpsCertAlert
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel = new MainViewModel();
        private readonly DispatcherTimer _uiTimer;
        private readonly Timer _checkTimer;
        private readonly TaskbarIcon _trayIcon;
        private Data _data;
        private bool _iconAnimationFlag;
        private string _sortingColumn = nameof(CheckViewModel.ValidTo);
        private ListSortDirection _sortingDirection = ListSortDirection.Ascending;

        public MainWindow()
        {
            InitializeComponent();

            DataContext = _viewModel;
            _trayIcon = (TaskbarIcon)Resources["TrayIcon"];

            _uiTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _uiTimer.Tick += UiTimer_Tick;

            _checkTimer = new Timer(1000)
            {
                AutoReset = false
            };
            _checkTimer.Elapsed += CheckTimer_Elapsed;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _viewModel.Version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? string.Empty;
            _data = Data.LoadFromFile(Path.Combine(AppContext.BaseDirectory, "data.xml"));

            RefreshChecks();
            UpdateTrayIcon();

            _uiTimer.Start();
            _checkTimer.Start();
        }

        private async void CheckTimer_Elapsed(object sender, ElapsedEventArgs e)
        {
            try
            {
                await Dispatcher.InvokeAsync(() => _viewModel.StatusText = "Processing...");

                await Engine.Exec(_data);
                _data.Save();
            }
            finally
            {
                await Dispatcher.InvokeAsync(() =>
                {
                    _viewModel.StatusText = string.Empty;
                    RefreshChecks();
                    UpdateTrayIcon();
                });

                _checkTimer.Interval = TimeSpan.FromMinutes(1).TotalMilliseconds;
                _checkTimer.Start();
            }
        }

        private void UiTimer_Tick(object sender, EventArgs e)
        {
            if (_viewModel.AutoRefresh)
            {
                RefreshChecks();
            }

            UpdateTrayIcon();
        }

        private void RefreshChecks()
        {
            if (_data == null)
            {
                return;
            }

            List<CheckViewModel> checks = _data.CheckList
                .Select(check => new CheckViewModel(check))
                .ToList();

            _viewModel.ReplaceChecks(checks);
            ApplySorting();
        }

        private void ApplySorting()
        {
            ICollectionView collectionView = CollectionViewSource.GetDefaultView(ChecksGrid.ItemsSource);
            if (collectionView == null)
            {
                return;
            }

            using (collectionView.DeferRefresh())
            {
                collectionView.SortDescriptions.Clear();
                collectionView.SortDescriptions.Add(new SortDescription(_sortingColumn, _sortingDirection));
            }

            foreach (DataGridColumn column in ChecksGrid.Columns)
            {
                column.SortDirection = column.SortMemberPath == _sortingColumn
                    ? (_sortingDirection == ListSortDirection.Ascending ? ListSortDirection.Ascending : ListSortDirection.Descending)
                    : null;
            }
        }

        private void UpdateTrayIcon()
        {
            _iconAnimationFlag = !_iconAnimationFlag;
            _trayIcon.IconSource = LoadIcon(_iconAnimationFlag ? GetStatusIcon() : "Resources/lock_green.ico");
        }

        private string GetStatusIcon()
        {
            if (_data == null || _data.CheckList.Count == 0)
            {
                return "Resources/lock_blue.ico";
            }

            Status maxStatus = _data.CheckList.Max(check => check.Status);

            switch (maxStatus)
            {
                case Status.UNKNOWN:
                    return "Resources/lock_blue.ico";
                case Status.OK:
                    return "Resources/lock_green.ico";
                case Status.EXPIRING:
                    return "Resources/lock_blue.ico";
                case Status.EXPIRED:
                case Status.ERROR:
                    return "Resources/lock_red.ico";
                case Status.OLD_DATA:
                default:
                    return "Resources/lock_blue.ico";
            }
        }

        private static ImageSource LoadIcon(string relativePath)
        {
            return BitmapFrame.Create(new Uri($"pack://application:,,,/{relativePath}", UriKind.Absolute));
        }

        private void ChecksGrid_Sorting(object sender, DataGridSortingEventArgs e)
        {
            string newColumnName = e.Column.SortMemberPath;
            if (string.IsNullOrWhiteSpace(newColumnName))
            {
                return;
            }

            if (newColumnName == _sortingColumn)
            {
                _sortingDirection = _sortingDirection == ListSortDirection.Ascending
                    ? ListSortDirection.Descending
                    : ListSortDirection.Ascending;
            }
            else
            {
                _sortingColumn = newColumnName;
                _sortingDirection = ListSortDirection.Ascending;
            }

            ApplySorting();
            e.Handled = true;
        }

        private void TrayIcon_TrayLeftMouseUp(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Normal;
            ShowInTaskbar = true;
            Activate();
        }

        private void MainWindow_StateChanged(object sender, EventArgs e)
        {
            if (WindowState == WindowState.Minimized)
            {
                ShowInTaskbar = false;
            }
        }

        private void RepositoryLink_Click(object sender, RoutedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://github.com/fhtino/stuff")
            {
                UseShellExecute = true
            });
        }

        private void MainWindow_Closing(object sender, CancelEventArgs e)
        {
            _uiTimer.Stop();
            _checkTimer.Stop();
            _checkTimer.Dispose();
            _trayIcon.Dispose();
        }
    }
}