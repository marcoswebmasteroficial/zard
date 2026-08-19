using System.Collections;
using System.Windows.Controls;

namespace ZardLauncher.Components
{
    public partial class MainContent : UserControl
    {
        public MainContent()
        {
            InitializeComponent();
        }

        public IEnumerable? NewsItemsSource
        {
            get => NewsPanel.ItemsSource;
            set => NewsPanel.ItemsSource = value;
        }
    }
}
