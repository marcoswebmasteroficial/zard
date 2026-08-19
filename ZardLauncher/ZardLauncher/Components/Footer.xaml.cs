using System.Windows.Controls;

namespace ZardLauncher.Components
{
    public partial class Footer : UserControl
    {
        public Footer()
        {
            InitializeComponent();

            var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            VersionTextBlock.Text = version == null ? "" : $"Versão {version.Major}.{version.Minor}.{version.Build}";
        }
    }
}
