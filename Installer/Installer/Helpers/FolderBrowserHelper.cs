using System.Windows.Forms;

namespace Installer.Helpers
{
    public static class FolderBrowserHelper
    {
        public static string? BrowseFolder(string initialPath, string description)
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = description,
                SelectedPath = initialPath,
                UseDescriptionForTitle = true
            };

            return dialog.ShowDialog() == DialogResult.OK ? dialog.SelectedPath : null;
        }
    }
}