using HCALib;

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
        public int AlertDays => _check.AlertDays;
        public string LastError => _check.LastError;
        public string ValidTo => _check.ValidToDT == System.DateTime.MinValue ? string.Empty : _check.ValidToDT.ToString("u");
        public string LastCheck => _check.LastCheckDT == System.DateTime.MinValue ? string.Empty : _check.LastCheckDT.ToString("u");
    }
}
