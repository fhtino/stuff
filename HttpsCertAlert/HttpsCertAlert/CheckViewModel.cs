using System;
using HCALib;

namespace HttpsCertAlert
{
    public sealed class CheckViewModel
    {
        public CheckViewModel(HttpsCheck check)
        {
            Group = check.Group;
            Url = check.Url;
            Status = check.Status;
            ExpirationDays = check.ValidToDT == DateTime.MinValue
                ? (int?)null
                : (int)Math.Floor(check.ValidToDT.Subtract(DateTime.UtcNow).TotalDays);
            ValidTo = check.ValidToDT;
            LastCheck = check.LastCheckDT;
            LastError = check.LastError;
        }

        public string Group { get; }

        public string Url { get; }

        public Status Status { get; }

        public int? ExpirationDays { get; }

        public DateTime ValidTo { get; }

        public DateTime LastCheck { get; }

        public string LastError { get; }
    }
}