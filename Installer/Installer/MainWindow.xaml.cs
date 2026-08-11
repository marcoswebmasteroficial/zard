using Installer.Models;
using System.Windows;

namespace Installer
{
   public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            this.DataContext = new Main();
        }
    }
}