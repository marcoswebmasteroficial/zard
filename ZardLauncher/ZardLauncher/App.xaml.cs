using System.Configuration;
using System.Data;
using System.Windows;
using ZardLauncher.Services;

namespace ZardLauncher
{

    public partial class App : Application
    {
        private const string MutexName = "ZardLauncher_SingleInstance_Mutex";
        private Mutex? _mutex;

        protected override void OnStartup(StartupEventArgs e)
        {
            if (!ElevationHelper.IsRunningAsAdministrator())
            {
                bool relaunched = ElevationHelper.TryRelaunchElevated();

                if (!relaunched)
                {
                    MessageBox.Show(
                        "O Zard Launcher precisa ser executado como administrador.",
                        "Zard Launcher",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }

                Shutdown();
                return;
            }

            _mutex = new Mutex(true, MutexName, out bool isNewInstance);

            if (!isNewInstance)
            {
                MessageBox.Show(
                    "O Zard launcher já está aberto.",
                    "Zard Launcher",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                Shutdown();
                return;
            }

            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _mutex?.ReleaseMutex();
            base.OnExit(e);
        }
    }

}
