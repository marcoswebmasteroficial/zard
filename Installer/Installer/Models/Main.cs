using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Installer.Services;
using Installer.Wizard;

namespace Installer.Models
{
    public sealed class Main : ObservableObject
    {
        private readonly NavigationController _navigation;
        private readonly InstallerService _installer;

        public WizardState State => _navigation.State;

        public ICommand NextCommand { get; }
        public ICommand BackCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand InstallCommand { get; }
        public ICommand CompleteCommand { get; }

        public Main()
        {
            _installer = new InstallerService();
            _navigation = new NavigationController();
            _navigation.StateChanged += () => OnPropertyChanged(nameof(State));

            NextCommand = new RelayCommand(_navigation.Next);
            BackCommand = new RelayCommand(_navigation.Back);
            InstallCommand = new AsyncRelayCommand(StartInstallAsync);
            CompleteCommand = new AsyncRelayCommand(async () =>
            {
                if (_navigation.State.Page is FinishViewModel finishVM)
                {
                    await _installer.FinalizeInstallation(
                        finishVM.InstallDirectory,
                        finishVM.CreateDesktopShortcut,
                        finishVM.RunAfterInstall
                    );
                }

                _navigation.Complete();
            });
            CancelCommand = new RelayCommand(() =>
            {
                if (_navigation.State.Page is ProgressViewModel)
                {
                    _installer.Cancel();
                }

                _navigation.Cancel();
            });
        }

        private async Task StartInstallAsync()
        {
            if (State.Page is not InstallPathViewModel pathVM) return;

            string chosenDirectory = pathVM.InstallDirectory;

            try
            {
                _navigation.Install();

                if (State.Page is ProgressViewModel progressVM)
                {    
                    await _installer.InstallAsync(chosenDirectory, progressVM.ReportProgress);
                    _navigation.Next();
                    if (_navigation.State.Page is FinishViewModel finishVM)
                    {
                        finishVM.InstallDirectory = chosenDirectory;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                _navigation.Back();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro durante a instalação: {ex.Message}");
                _navigation.Back();
            }
        }
    }
}