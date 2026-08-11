using System.Configuration;
using System.Data;
using System.Windows;

namespace ZardLauncher
{

    public partial class App : Application
    {
        private const string MutexName = "ZardLauncher_SingleInstance_Mutex";
        private Mutex? _mutex;

        protected override void OnStartup(StartupEventArgs e)
        {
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
