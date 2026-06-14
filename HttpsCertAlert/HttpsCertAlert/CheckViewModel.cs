using HCALib;
using System;

namespace HttpsCertAlert
{
    /// <summary>
    /// ViewModel wrapper for HttpsCheck to support WPF data binding.
    /// </summary>
    public class CheckViewModel
    {
        private readonly HttpsCheck _check;

        public CheckViewModel(HttpsCheck check)
        {
            _check = check;
        }

        public string Group => _check.Group;
        public string URL => _check.Url;
        public Status Status => _check.Status;
        public int? ExpirationDays => _check.ValidToDT != DateTime.MinValue 
            ? (int?)Math.Ceiling((_check.ValidToDT - DateTime.UtcNow).TotalDays)
            : null;
        public DateTime ValidTo => _check.ValidToDT;
        public DateTime LastCheck => _check.LastCheckDT;
        public string? LastError => _check.LastError;
    }
}
