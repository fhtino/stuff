using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace HttpsCertAlert
{
    public sealed class MainViewModel : INotifyPropertyChanged
    {
        private string _statusText = string.Empty;
        private string _version = "1.0.0.0";
        private string _sortColumn = "ValidTo";
        private bool _sortAscending = true;

        public ObservableCollection<CheckViewModel> Checks { get; } = new();

        public string StatusText
        {
            get => _statusText;
            set { _statusText = value; OnPropertyChanged(); }
        }

        public string Version
        {
            get => _version;
            set { _version = value; OnPropertyChanged(); }
        }

        public string SortColumn
        {
            get => _sortColumn;
            set { _sortColumn = value; OnPropertyChanged(); }
        }

        public bool SortAscending
        {
            get => _sortAscending;
            set { _sortAscending = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
