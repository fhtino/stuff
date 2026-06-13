using HCALib;
using System;

namespace HttpsCertAlert
{
    public class CheckViewModel
    {
        public HttpsCheck Model { get; }

        public CheckViewModel(HttpsCheck check)
        {
            Model = check ?? throw new ArgumentNullException(nameof(check));
        }

        public string Url => Model.Url;
        public string Group => Model.Group;
        public bool Active => Model.Active;
        public int AlertDays => Model.AlertDays;
        
        public DateTime LastCheckDT => Model.LastCheckDT;
        public string LastCheckText => Model.LastCheckDT == DateTime.MinValue ? "" : Model.LastCheckDT.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");

        public DateTime ValidToDT => Model.ValidToDT;
        public string ValidToText => Model.ValidToDT == DateTime.MinValue ? "" : Model.ValidToDT.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");

        public Status Status => Model.Status;
        public string LastError => Model.LastError;
    }
}