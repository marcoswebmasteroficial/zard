using Installer.Models;

namespace Installer.Wizard
{
    public sealed class NavigationController
    {
        private readonly List<WizardState> _states;
        private int _index;

        public WizardState State => _states[_index];
        public event Action? StateChanged;

        public NavigationController()
        {

            var termsVM = new TermsViewModel();
            var pathVM = new InstallPathViewModel();

            _states = new List<WizardState> {

        new WizardState(
          page: new WelcomeViewModel(),
          backVisible: false,
          nextVisible: true,
          cancelVisible: false,
          installVisible: false,
          completeVisible: false,
          backEnabled: false,
          nextEnabled: true,
          installEnabled: false
        ),

        new WizardState(
          page: termsVM,
          backVisible: true,
          nextVisible: true,
          cancelVisible: false,
          installVisible: false,
          completeVisible: false,
          backEnabled: true,
          nextEnabled: false,
          installEnabled: false
        ),

        new WizardState(
          page: pathVM,
          backVisible: true,
          nextVisible: false,
          cancelVisible: false,
          installVisible: true,
          completeVisible: false,
          backEnabled: true,
          nextEnabled: false,
          installEnabled: pathVM.IsValid()
        ),

        new WizardState(
          page: new ProgressViewModel(),
          backVisible: false,
          nextVisible: false,
          cancelVisible: true,
          installVisible: false,
          completeVisible: false,
          backEnabled: false,
          nextEnabled: false,
          installEnabled: false
        ),

        new WizardState(
          page: new FinishViewModel(),
          backVisible: false,
          nextVisible: false,
          cancelVisible: false,
          installVisible: false,
          completeVisible: true,
          backEnabled: false,
          nextEnabled: false,
          installEnabled: false
        )
      };

            termsVM.PropertyChanged += (s, e) => {
                if (e.PropertyName == nameof(TermsViewModel.TermsAccepted))
                {

                    var old = _states[1];
                    _states[1] = new WizardState(
                      old.Page,
                      old.BackVisible, old.NextVisible, old.CancelVisible, old.InstallVisible, old.CompleteVisible,
                      old.BackEnabled,
                      nextEnabled: termsVM.TermsAccepted,
                      old.InstallEnabled
                    );

                    if (_index == 1) StateChanged?.Invoke();
                }
            };

            pathVM.PropertyChanged += (s, e) => {
                if (e.PropertyName == nameof(InstallPathViewModel.InstallDirectory))
                {

                    var old = _states[2];
                    _states[2] = new WizardState(
                      old.Page, old.BackVisible, old.NextVisible, old.CancelVisible,
                      old.InstallVisible, old.CompleteVisible, old.BackEnabled, old.NextEnabled,
                      installEnabled: pathVM.IsValid()
                    );

                    if (_index == 2) StateChanged?.Invoke();
                }
            };

        }

        public void Next()
        {
            if (_index < _states.Count - 1)
            {
                _index++;
                StateChanged?.Invoke();
            }
        }
        public void Back()
        {
            if (_index > 0)
            {
                _index--;
                StateChanged?.Invoke();
            }
        }
        public void Install()
        {
            _index = 3;
            StateChanged?.Invoke();
        }
        public void Complete()
        {
            System.Windows.Application.Current.Shutdown();
        }
        public void Cancel()
        {
            if (_index == 3 && State.Page is ProgressViewModel progress)
            {
                progress.Cancel();
                System.Windows.MessageBox.Show("A instalação foi cancelada pelo usuário.",
                  "Atenção", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);

                _index = 2;
                StateChanged?.Invoke();
            }
            else
            {
                System.Windows.Application.Current.Shutdown();
            }
        }
    }
}