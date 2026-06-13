using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace HttpsCertAlert
{
    public sealed class MainViewModel : INotifyPropertyChanged
    {
        private bool _autoRefresh = true;
        private string _statusText = string.Empty;
        private string _version = string.Empty;

        public ObservableCollection<CheckViewModel> Checks { get; } = new ObservableCollection<CheckViewModel>();

        public bool AutoRefresh
        {
            get => _autoRefresh;
            set
            {
                if (_autoRefresh == value)
                {
                    return;
                }

                _autoRefresh = value;
                OnPropertyChanged();
            }
        }

        public string StatusText
        {
            get => _statusText;
            set
            {
                if (_statusText == value)
                {
                    return;
                }

                _statusText = value;
                OnPropertyChanged();
            }
        }

        public string Version
        {
            get => _version;
            set
            {
                if (_version == value)
                {
                    return;
                }

                _version = value;
                OnPropertyChanged();
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public void ReplaceChecks(IEnumerable<CheckViewModel> checks)
        {
            Checks.Clear();

            foreach (CheckViewModel check in checks)
            {
                Checks.Add(check);
            }
        }

        private void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}