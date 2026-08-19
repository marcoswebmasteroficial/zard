using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ZardLauncher.Components
{
    public partial class Header : UserControl
    {
        public event RoutedEventHandler? LogoutClick;

        public Header()
        {
            InitializeComponent();
        }

        public void SetLoggedIn(bool isLoggedIn)
        {
            LogoutButton.Visibility = isLoggedIn ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var window = Window.GetWindow(this);
            if (window == null)
                return;

            if (e.ClickCount == 2)
            {
                window.WindowState =
                    window.WindowState == WindowState.Maximized
                        ? WindowState.Normal
                        : WindowState.Maximized;

                return;
            }

            if (e.ButtonState == MouseButtonState.Pressed)
                window.DragMove();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            var window = Window.GetWindow(this);
            if (window != null)
                window.WindowState = WindowState.Minimized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Window.GetWindow(this)?.Close();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            LogoutClick?.Invoke(this, e);
        }
    }
}
