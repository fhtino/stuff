using HCALib;

namespace HttpsCertAlert
{
    public sealed class CheckViewModel
    {
        private readonly HttpsCheck _check;

        public CheckViewModel(HttpsCheck check) => _check = check;

        public string Group => _check.Group ?? string.Empty;
        public string Url => _check.Url ?? string.Empty;
        public Status Status => _check.Status;
        public int? ExpirationDays => _check.ValidToDT != DateTime.MinValue ? (int?)DateTime.UtcNow.Subtract(_check.ValidToDT).TotalDays : null;
        public DateTime ValidTo => _check.ValidToDT;
        public DateTime LastCheck => _check.LastCheckDT;
        public string LastError => _check.LastError ?? string.Empty;
    }
}
