using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace HttpsCertAlert
{
    public sealed class MainViewModel : INotifyPropertyChanged
    {
        private string _statusText = string.Empty;
        private string _version = string.Empty;

        public event PropertyChangedEventHandler PropertyChanged;

        public ObservableCollection<CheckViewModel> Checks { get; } = new ObservableCollection<CheckViewModel>();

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
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StatusText)));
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
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Version)));
            }
        }

        public void ReplaceChecks(IEnumerable<CheckViewModel> checks)
        {
            Checks.Clear();

            foreach (var check in checks)
            {
                Checks.Add(check);
            }
        }
    }
}
