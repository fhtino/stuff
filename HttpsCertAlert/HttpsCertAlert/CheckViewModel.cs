using HCALib;

namespace HttpsCertAlert
{
    public sealed class CheckViewModel
    {
        public CheckViewModel(HttpsCheck check)
        {
            Group = check.Group ?? string.Empty;
            Url = check.Url ?? string.Empty;
            Status = check.Status.ToString();
            ValidTo = check.ValidToDT;
            LastCheck = check.LastCheckDT;
            LastError = check.LastError ?? string.Empty;

            ExpirationDays = check.ValidToDT != DateTime.MinValue
                ? (int)Math.Round(DateTime.UtcNow.Subtract(check.ValidToDT).TotalDays, MidpointRounding.AwayFromZero)
                : 0;
        }

        public string Group { get; }
        public string Url { get; }
        public string Status { get; }
        public int ExpirationDays { get; }
        public DateTime ValidTo { get; }
        public DateTime LastCheck { get; }
        public string LastError { get; }
    }
}
