using System.Collections;
using System.Windows;
using System.Windows.Controls;

namespace ZardLauncher.Components
{
    public partial class News : UserControl
    {
        public News()
        {
            InitializeComponent();
        }

        public IEnumerable? ItemsSource
        {
            get => NewsItemsControl.ItemsSource;
            set => NewsItemsControl.ItemsSource = value;
        }

        private void VerMais_Click(object sender, RoutedEventArgs e)
        {
        }
    }
}
