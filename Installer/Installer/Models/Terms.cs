using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.IO;
using System.Windows;

namespace Installer.Models
{
    public partial class TermsViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool termsAccepted;

        [ObservableProperty]
        private string termsText = string.Empty;

        public TermsViewModel()
        {
            LoadTermsFromResource();
        }

        private void LoadTermsFromResource()
        {
            try
            {
                var uri = new Uri("pack://application:,,,/Assets/terms.txt");
                var resourceInfo = Application.GetResourceStream(uri);

                using var reader = new StreamReader(resourceInfo.Stream);
                TermsText = reader.ReadToEnd();
            }
            catch (Exception ex)
            {
                TermsText = $"Erro ao carregar os termos:\n{ex.Message}";
            }
        }
    }
}