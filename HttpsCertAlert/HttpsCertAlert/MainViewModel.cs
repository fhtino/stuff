using System.Collections.ObjectModel;
using System.Reflection;

namespace HttpsCertAlert
{
    public sealed class MainViewModel
    {
        public ObservableCollection<CheckViewModel> Checks { get; } = new();

        public string Version => Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? string.Empty;

        public string StatusText { get; set; } = string.Empty;
    }
}
