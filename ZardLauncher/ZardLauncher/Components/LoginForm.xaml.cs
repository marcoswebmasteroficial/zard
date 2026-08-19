using System.Windows;
using System.Windows.Controls;

namespace ZardLauncher.Components
{
    public partial class LoginForm : UserControl
    {
        public event RoutedEventHandler? LoginClick;

        public LoginForm()
        {
            InitializeComponent();
        }

        public string Username => UsernameBox.Text.Trim();

        public string Password => PasswordBox.Password;

        public bool RememberLogin => RememberCheckBox.IsChecked == true;

        public bool IsSubmitEnabled
        {
            get => SubmitButton.IsEnabled;
            set => SubmitButton.IsEnabled = value;
        }

        public void SetRememberedUsername(string? username)
        {
            if (string.IsNullOrEmpty(username))
                return;

            UsernameBox.Text = username;
            RememberCheckBox.IsChecked = true;
        }

        public void ClearFields()
        {
            UsernameBox.Text = "";
            PasswordBox.Password = "";
            RememberCheckBox.IsChecked = false;
            HideError();
        }

        public void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;
        }

        public void HideError()
        {
            ErrorText.Visibility = Visibility.Collapsed;
        }

        private void SubmitButton_Click(object sender, RoutedEventArgs e)
        {
            LoginClick?.Invoke(this, e);
        }
    }
}
