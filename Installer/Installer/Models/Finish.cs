using CommunityToolkit.Mvvm.ComponentModel;

namespace Installer.Models
{
    public partial class FinishViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool runAfterInstall = true;

        [ObservableProperty]
        private bool createDesktopShortcut = true;

        public string InstallDirectory { get; set; } = string.Empty;
    }
}
