using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Installer.Helpers;
using System.IO;

namespace Installer.Models
{
    public partial class InstallPathViewModel : ObservableObject
    {
        [ObservableProperty]
        private string installDirectory;

        public IRelayCommand BrowseFolderCommand { get; }

        public InstallPathViewModel()
        {
            installDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "ZardOnline");

            BrowseFolderCommand = new RelayCommand(BrowseFolder);
        }

        private void BrowseFolder()
        {
            var selectedPath = FolderBrowserHelper.BrowseFolder(
                InstallDirectory,
                "Selecione a pasta de instalação");

            if (!string.IsNullOrWhiteSpace(selectedPath))
            {
                InstallDirectory = selectedPath;
            }
        }

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(InstallDirectory)
                   && Path.IsPathRooted(InstallDirectory);
        }
    }
}
