using CommunityToolkit.Mvvm.ComponentModel;
using Installer.Services;


namespace Installer.Models
{
    public partial class ProgressViewModel : ObservableObject
    {
        private readonly InstallerService _service;

        [ObservableProperty]
        private int percent;

        public ProgressViewModel()
        {
            _service = new InstallerService();
            Percent = 0;
        }

        public void ReportProgress(int value) 
        {
            Percent = value;
        }

        public void Cancel()
        {
            _service.Cancel();
        }
    }
}