using HCALib;
using System;

namespace HttpsCertAlert
{
    public sealed class CheckViewModel
    {
        private readonly HttpsCheck _check;

        public CheckViewModel(HttpsCheck check)
        {
            _check = check;
        }

        public string Group => _check.Group;

        public string Url => _check.Url;

        public Status Status => _check.Status;

        public int? ExpirationDays => _check.ValidToDT == DateTime.MinValue
            ? null
            : (int?)DateTime.UtcNow.Subtract(_check.ValidToDT).TotalDays;

        public DateTime ValidTo => _check.ValidToDT;

        public DateTime LastCheck => _check.LastCheckDT;

        public string LastError => _check.LastError;
    }
}