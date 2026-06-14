using HCALib;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;

namespace HttpsCertAlert
{
    /// <summary>
    /// Main ViewModel for the WPF application.
    /// Holds the collection of checks and status information.
    /// </summary>
    public class MainViewModel : INotifyPropertyChanged
    {
        private ObservableCollection<CheckViewModel> _checks = new();
        private string _statusText = string.Empty;
        private string _version = string.Empty;

        public ObservableCollection<CheckViewModel> Checks
        {
            get => _checks;
            set => SetProperty(ref _checks, value);
        }

        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        public string Version
        {
            get => _version;
            set => SetProperty(ref _version, value);
        }

        /// <summary>
        /// Updates the checks collection from the data.
        /// </summary>
        public void UpdateChecks(Data data)
        {
            var newChecks = data.CheckList
                .Select(x => new CheckViewModel(x))
                .ToList();

            // Apply sorting if needed (or this could be done in the UI)
            Checks = new ObservableCollection<CheckViewModel>(newChecks);
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (Equals(field, value))
                return false;

            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }
}
