using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using HCALib;

namespace HttpsCertAlert
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private ObservableCollection<CheckViewModel> _checks = new ObservableCollection<CheckViewModel>();
        private string _statusText;
        private string _versionText;
        private bool _continuousCheck;

        public bool ContinuousCheck
        {
            get => _continuousCheck;
            set
            {
                _continuousCheck = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<CheckViewModel> Checks
        {
            get => _checks;
            set
            {
                _checks = value;
                OnPropertyChanged();
            }
        }

        public string StatusText
        {
            get => _statusText;
            set
            {
                _statusText = value;
                OnPropertyChanged();
            }
        }

        public string VersionText
        {
            get => _versionText;
            set
            {
                _versionText = value;
                OnPropertyChanged();
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}