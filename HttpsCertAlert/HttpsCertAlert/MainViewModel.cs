using HCALib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace HttpsCertAlert
{
    public sealed class MainViewModel : INotifyPropertyChanged
    {
        private readonly ImageSource _windowIcon;
        private readonly ImageSource _trayBlueIcon;
        private readonly ImageSource _trayGreenIcon;
        private readonly ImageSource _trayRedIcon;
        private readonly RelayCommand _restoreWindowCommand;
        private string _statusText = string.Empty;
        private string _version = string.Empty;
        private bool _autoRefresh = true;
        private string _sortColumn = nameof(CheckViewModel.ValidTo);
        private ListSortDirection _sortDirection = ListSortDirection.Ascending;
        private ImageSource _trayIcon;

        public MainViewModel()
        {
            _windowIcon = ConvertIcon(Properties.Resources.world_blue);
            _trayBlueIcon = ConvertIcon(Properties.Resources.lock_blue);
            _trayGreenIcon = ConvertIcon(Properties.Resources.lock_green);
            _trayRedIcon = ConvertIcon(Properties.Resources.lock_red);
            _trayIcon = _trayBlueIcon;
            _restoreWindowCommand = new RelayCommand(() => RestoreWindowRequested?.Invoke());
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public event Action RestoreWindowRequested;

        public ObservableCollection<CheckViewModel> Checks { get; } = new ObservableCollection<CheckViewModel>();

        public ImageSource WindowIcon => _windowIcon;

        public ImageSource TrayIcon
        {
            get => _trayIcon;
            private set
            {
                if (!ReferenceEquals(_trayIcon, value))
                {
                    _trayIcon = value;
                    OnPropertyChanged(nameof(TrayIcon));
                }
            }
        }

        public RelayCommand RestoreWindowCommand => _restoreWindowCommand;

        public string StatusText
        {
            get => _statusText;
            set
            {
                if (_statusText != value)
                {
                    _statusText = value;
                    OnPropertyChanged(nameof(StatusText));
                }
            }
        }

        public string Version
        {
            get => _version;
            set
            {
                if (_version != value)
                {
                    _version = value;
                    OnPropertyChanged(nameof(Version));
                }
            }
        }

        public bool AutoRefresh
        {
            get => _autoRefresh;
            set
            {
                if (_autoRefresh != value)
                {
                    _autoRefresh = value;
                    OnPropertyChanged(nameof(AutoRefresh));
                }
            }
        }

        public string SortColumn => _sortColumn;

        public ListSortDirection SortDirection => _sortDirection;

        public void SetChecks(IEnumerable<HttpsCheck> checks)
        {
            Checks.Clear();

            foreach (var check in checks)
            {
                Checks.Add(new CheckViewModel(check));
            }

            ApplySort(_sortColumn, _sortDirection);
        }

        public void RefreshChecks()
        {
            CollectionViewSource.GetDefaultView(Checks)?.Refresh();
        }

        public void ApplySort(string sortColumn)
        {
            if (string.IsNullOrWhiteSpace(sortColumn))
            {
                return;
            }

            if (string.Equals(_sortColumn, sortColumn, StringComparison.OrdinalIgnoreCase))
            {
                _sortDirection = _sortDirection == ListSortDirection.Ascending
                    ? ListSortDirection.Descending
                    : ListSortDirection.Ascending;
            }
            else
            {
                _sortColumn = sortColumn;
                _sortDirection = ListSortDirection.Ascending;
            }

            ApplySort(_sortColumn, _sortDirection);
            OnPropertyChanged(nameof(SortColumn));
            OnPropertyChanged(nameof(SortDirection));
        }

        public void UpdateTrayIcon(Status status, bool animate)
        {
            TrayIcon = animate ? GetSeverityIcon(status) : _trayGreenIcon;
        }

        private void ApplySort(string sortColumn, ListSortDirection sortDirection)
        {
            var view = CollectionViewSource.GetDefaultView(Checks);
            if (view == null)
            {
                return;
            }

            var property = typeof(CheckViewModel).GetProperty(sortColumn, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
            if (property == null)
            {
                return;
            }

            using (view.DeferRefresh())
            {
                view.SortDescriptions.Clear();
                view.SortDescriptions.Add(new SortDescription(property.Name, sortDirection));
            }
        }

        private ImageSource GetSeverityIcon(Status status)
        {
            switch (status)
            {
                case Status.OK:
                    return _trayGreenIcon;
                case Status.EXPIRING:
                case Status.UNKNOWN:
                case Status.OLD_DATA:
                    return _trayBlueIcon;
                case Status.EXPIRED:
                case Status.ERROR:
                    return _trayRedIcon;
                default:
                    return _trayBlueIcon;
            }
        }

        private static ImageSource ConvertIcon(System.Drawing.Icon icon)
        {
            var imageSource = Imaging.CreateBitmapSourceFromHIcon(
                icon.Handle,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());

            imageSource.Freeze();
            return imageSource;
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}