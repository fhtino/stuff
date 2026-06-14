using System;
using HCALib;

namespace HttpsCertAlert
{
    public sealed class CheckViewModel
    {
        public CheckViewModel(HttpsCheck check)
        {
            Group = check.Group;
            URL = check.Url;
            Status = check.Status;
            ExpirationDays = check.ValidToDT != DateTime.MinValue ? (int?)DateTime.UtcNow.Subtract(check.ValidToDT).TotalDays : null;
            ValidTo = check.ValidToDT;
            LastCheck = check.LastCheckDT;
            LastError = check.LastError;
        }

        public string Group { get; }

        public string URL { get; }

        public Status Status { get; }

        public int? ExpirationDays { get; }

        public DateTime ValidTo { get; }

        public DateTime LastCheck { get; }

        public string LastError { get; }
    }
}
