namespace Installer.Wizard
{
    public sealed class WizardState
    {
        public object Page { get; }

        public bool BackVisible { get; }
        public bool NextVisible { get; }
        public bool CancelVisible { get; }
        public bool InstallVisible { get; }
        public bool CompleteVisible { get; }

        public bool BackEnabled { get; }
        public bool NextEnabled { get; }
        public bool InstallEnabled { get; }

        public WizardState(
            object page,
            bool backVisible,
            bool nextVisible,
            bool cancelVisible,
            bool installVisible,
            bool completeVisible,
            bool backEnabled,
            bool nextEnabled,
            bool installEnabled)
        {
            Page = page;

            BackVisible = backVisible;
            NextVisible = nextVisible;
            CancelVisible = cancelVisible;
            InstallVisible = installVisible;
            CompleteVisible = completeVisible;

            BackEnabled = backEnabled;
            NextEnabled = nextEnabled;
            InstallEnabled = installEnabled;
        }
    }
}
