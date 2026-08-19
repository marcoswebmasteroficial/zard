using System.Collections;
using System.Windows;
using System.Windows.Controls;

namespace ZardLauncher.Components
{
    public partial class LoginView : UserControl
    {
        public event RoutedEventHandler? LoginClick;

        public LoginView()
        {
            InitializeComponent();
        }

        public IEnumerable? NewsItemsSource
        {
            get => NewsPanel.ItemsSource;
            set => NewsPanel.ItemsSource = value;
        }

        public string Username => LoginFormControl.Username;

        public string Password => LoginFormControl.Password;

        public bool RememberLogin => LoginFormControl.RememberLogin;

        public bool IsSubmitEnabled
        {
            get => LoginFormControl.IsSubmitEnabled;
            set => LoginFormControl.IsSubmitEnabled = value;
        }

        public void SetRememberedUsername(string? username) => LoginFormControl.SetRememberedUsername(username);

        public void ClearFields() => LoginFormControl.ClearFields();

        public void ShowError(string message) => LoginFormControl.ShowError(message);

        public void HideError() => LoginFormControl.HideError();

        private void LoginFormControl_LoginClick(object sender, RoutedEventArgs e)
        {
            LoginClick?.Invoke(this, e);
        }
    }
}
