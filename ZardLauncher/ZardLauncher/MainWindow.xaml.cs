using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using ZardLauncher.Models;
using ZardLauncher.Services;
using static ZardLauncher.Services.ManifestService;

namespace ZardLauncher
{
    public partial class MainWindow : Window
    {
        private ChunkManifest? _manifest;
        private List<PendingChunk> _pendingChunks = new();

        public ObservableCollection<NewsItem> News { get; } = new();

        public MainWindow()
        {
            InitializeComponent();
            NewsItemsControl.ItemsSource = News;
            PlayButton.IsEnabled = false;

            PercentLabel.Text = "";
            DownloadProgressBar.Value = 0;
            SizeLabel.Text = "";
            SpeedLabel.Text = "";
            EtaLabel.Text = "";

            Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadNewsAsync();
            await CheckForUpdatesAsync();
        }

        private async Task LoadNewsAsync()
        {
            try
            {
                var newsService = new NewsService();
                var newsFromApi = await newsService.GetNewsAsync(AppConfig.NewsUrl);

                News.Clear();
                foreach (var item in newsFromApi)
                {
                    News.Add(new NewsItem(item.Title, item.Description, item.Date));
                }
            }
            catch
            {
                // Se o servidor de notícias estiver fora do ar, o launcher continua funcionando
                // só sem mostrar novidades — não trava o fluxo de update/jogo por causa disso.
            }
        }
        private void SetStatus(string label, double percent)
        {
            StatusLabel.Text = label;
            StatusPercentLabel.Text = $"{percent:0}%";
            StatusProgressBar.Value = percent;
        }
        private async Task CheckForUpdatesAsync()
        {
            try
            {
                PlayButton.Content = "VERIFICANDO...";
                PlayButton.IsEnabled = false;

                SetStatus("INICIALIZANDO...", 0);
                PercentLabel.Text = "";
                DownloadProgressBar.Value = 0;
                SizeLabel.Text = "";
                SpeedLabel.Text = "";
                EtaLabel.Text = "";

                var healthService = new HealthService();
                bool serverOnline = await healthService.IsServerOnlineAsync(AppConfig.HealthUrl);

                if (!serverOnline)
                {
                    SetStatus("SERVIDOR EM MANUTENÇÃO", 0);
                    PlayButton.Content = "EM MANUTENÇÃO";
                    PlayButton.IsEnabled = true;
                    return;
                }

                SetStatus("VERIFICANDO ARQUIVOS...", 10);

                var manifestService = new ChunkManifestService();
                _manifest = await manifestService.GetManifestAsync(AppConfig.ManifestUrl);

                var comparisonService = new ChunkComparisonService();
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                _pendingChunks = comparisonService.GetChunksNeedingDownload(_manifest, baseDir, _manifest.ChunkSize);

                if (_pendingChunks.Count == 0)
                {
                    SetStatus("FINALIZADO", 100);
                    PlayButton.Content = "JOGAR";
                }
                else
                {
                    SetStatus("ATUALIZAÇÃO DISPONÍVEL", 0);
                    PlayButton.Content = "ATUALIZAR";
                }

                PlayButton.IsEnabled = true;
            }
            catch (Exception ex)
            {
                SetStatus("ERRO AO VERIFICAR", 0);
                PlayButton.Content = "TENTAR NOVAMENTE";
                PlayButton.IsEnabled = true;
                MessageBox.Show($"Erro:\n{ex.Message}", "Erro");
            }
        }

        private async Task DownloadUpdatesAsync()
        {
            if (_manifest == null || _pendingChunks.Count == 0)
                return;

            try
            {
                PlayButton.IsEnabled = false;
                StatusLabel.Text = "BAIXANDO ATUALIZAÇÕES";
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;

                var progress = new Progress<DownloadProgressInfo>(info =>
                {
                    double percent = info.TotalBytes == 0 ? 0 : (double)info.BytesDownloaded / info.TotalBytes * 100.0;

                    DownloadProgressBar.Value = percent;
                    PercentLabel.Text = $"{percent:0}%";
                    SizeLabel.Text = $"{FormatBytes(info.BytesDownloaded)} / {FormatBytes(info.TotalBytes)}";
                    SpeedLabel.Text = $"{FormatBytes((long)info.SpeedBytesPerSecond)}/s";

                    long remainingBytes = info.TotalBytes - info.BytesDownloaded;
                    double secondsRemaining = info.SpeedBytesPerSecond > 0
                        ? remainingBytes / info.SpeedBytesPerSecond
                        : 0;
                    EtaLabel.Text = $"Tempo restante: {FormatTime(secondsRemaining)}";

                    // mapeia o % do download (0-100) pra faixa 25-90 da barra de status
                    double statusPercent = 25 + (percent / 100.0) * (90 - 25);
                    SetStatus("BAIXANDO ATUALIZAÇÃO...", statusPercent);
                });

                var downloadService = new ChunkDownloadService();
                SetStatus("BAIXANDO ATUALIZAÇÃO...", 25);
                await downloadService.DownloadAndApplyChunksAsync(_pendingChunks, _manifest, baseDir, progress);

                _pendingChunks.Clear();
              
                SetStatus("APLICANDO PATCH...", 95);
                await Task.Delay(300); // dá um respiro visual pra essa etapa aparecer

                _pendingChunks.Clear();
                SetStatus("FINALIZADO", 100);
                PercentLabel.Text = "";
                SizeLabel.Text = "";
                SpeedLabel.Text = "";
                EtaLabel.Text = "";
                PlayButton.Content = "JOGAR";
            }
            catch (Exception ex)
            {
                SetStatus("ERRO AO ATUALIZAR", StatusProgressBar.Value);
                PlayButton.Content = "TENTAR NOVAMENTE";
                MessageBox.Show($"Erro:\n{ex.Message}", "Erro");
            }
            finally
            {
                PlayButton.IsEnabled = true;
            }
        }

        private static string FormatBytes(long bytes)
        {
            string[] units = { "B", "KB", "MB", "GB" };
            double size = bytes;
            int unitIndex = 0;
            while (size >= 1024 && unitIndex < units.Length - 1)
            {
                size /= 1024;
                unitIndex++;
            }
            return $"{size:0.##} {units[unitIndex]}";
        }

        private static string FormatTime(double seconds)
        {
            var ts = TimeSpan.FromSeconds(Math.Max(seconds, 0));
            return ts.ToString(ts.TotalHours >= 1 ? @"hh\:mm\:ss" : @"mm\:ss");
        }

        // ---------- Chrome customizado ----------
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                return;
            }
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            // TODO: abrir janela/painel de configurações
        }

        private void VerMais_Click(object sender, RoutedEventArgs e)
        {
            // TODO: abrir página completa de notícias (site ou fórum)
        }

        // ---------- Ação principal ----------
        private async void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            if (_pendingChunks.Count > 0)
            {
                await DownloadUpdatesAsync();
                return;
            }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string gamePath = Path.Combine(baseDir, AppConfig.GameExecutableName);

            if (!File.Exists(gamePath))
            {
                MessageBox.Show(
                    $"Executável do jogo não encontrado:\n{gamePath}",
                    "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                PlayButton.IsEnabled = false;
                PlayButton.Content = "INICIANDO...";

                Process.Start(new ProcessStartInfo(gamePath)
                {
                    UseShellExecute = true,
                    WorkingDirectory = baseDir
                });

                await Task.Delay(1500);
                Close();
            }
            catch (Exception ex)
            {
                PlayButton.IsEnabled = true;
                PlayButton.Content = "JOGAR";
                MessageBox.Show($"Não foi possível iniciar o jogo:\n{ex.Message}",
                    "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public class NewsItem
    {
        public string Title { get; }
        public string Description { get; }
        public string Date { get; }

        public NewsItem(string title, string description, string date)
        {
            Title = title;
            Description = description;
            Date = date;
        }
    }
}