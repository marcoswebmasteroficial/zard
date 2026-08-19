using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using ZardLauncher.Models;
using ZardLauncher.Services;
using static ZardLauncher.Services.ManifestService;

namespace ZardLauncher
{
    public partial class MainWindow : Window
    {
        private static readonly TimeSpan SessionCheckInterval = TimeSpan.FromSeconds(10);

        private ChunkManifest? _manifest;
        private List<PendingChunk> _pendingChunks = new();
        private string? _tokenFilePath;
        private string? _currentToken;
        private DispatcherTimer? _sessionCheckTimer;

        private readonly Components.MainContent _dashboardView = new();
        private readonly Components.LoginView _loginView = new();
        private SplashWindow? _splash;

        public ObservableCollection<NewsItem> News { get; } = new();

        public MainWindow()
        {
            InitializeComponent();

            _splash = new SplashWindow();
            _splash.Show();

            _dashboardView.NewsItemsSource = News;
            _loginView.NewsItemsSource = News;
            _loginView.LoginClick += LoginView_LoginClick;

            PlayButton.IsEnabled = false;

            SizeLabel.Text = "";
            SpeedLabel.Text = "";
            EtaLabel.Text = "";

            Loaded += MainWindow_Loaded;
        }

        private void RootClipGrid_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RootClipGeometry.Rect = new Rect(0, 0, e.NewSize.Width, e.NewSize.Height);
        }

        private async void MainWindow_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            try
            {
                await RouteInitialScreenAsync();
            }
            catch
            {
                ShowLogin();
            }
        }

        private async Task RouteInitialScreenAsync()
        {
            _ = LoadNewsAsync();

            var tokenStorage = new TokenStorageService();
            string? savedToken = tokenStorage.LoadPersistentToken();

            if (!string.IsNullOrEmpty(savedToken))
            {
                SetStatus("VERIFICANDO SESSÃO...", 0);

                var authService = new AuthService();
                bool tokenValid = await authService.IsTokenValidAsync(savedToken);

                if (tokenValid)
                {
                    _tokenFilePath = tokenStorage.SaveTokenToTempFile(savedToken);
                    _currentToken = savedToken;
                    AppHeader.SetLoggedIn(true);
                    ShowDashboard();
                    StartSessionCheckTimer();
                    await CheckForUpdatesAsync();
                    return;
                }

                tokenStorage.DeletePersistentToken();
            }

            PrefillRememberedLogin();

            PlayButton.Content = "ENTRAR";
            PlayButton.IsEnabled = false;
            ShowLogin();

            await CheckServerHealthForLoginAsync();
        }

        private async Task CheckServerHealthForLoginAsync()
        {
            var healthService = new HealthService();
            bool serverOnline = await healthService.IsServerOnlineAsync(AppConfig.HealthUrl);

            if (!serverOnline)
            {
                _loginView.ShowError("Servidor em manutenção. Tente novamente mais tarde.");
            }
        }

        private void StartSessionCheckTimer()
        {
            _sessionCheckTimer?.Stop();

            _sessionCheckTimer = new DispatcherTimer
            {
                Interval = SessionCheckInterval,
            };
            _sessionCheckTimer.Tick += SessionCheckTimer_Tick;
            _sessionCheckTimer.Start();
        }

        private void StopSessionCheckTimer()
        {
            if (_sessionCheckTimer == null)
                return;

            _sessionCheckTimer.Stop();
            _sessionCheckTimer.Tick -= SessionCheckTimer_Tick;
            _sessionCheckTimer = null;
        }

        private async void SessionCheckTimer_Tick(object? sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_currentToken))
                return;

            var authService = new AuthService();
            bool tokenValid = await authService.IsTokenValidAsync(_currentToken);

            if (!tokenValid)
                Logout("Sua sessão expirou (provavelmente a senha foi alterada). Faça login novamente.");
        }

        private void PrefillRememberedLogin()
        {
            var tokenStorage = new TokenStorageService();
            string? rememberedUsername = tokenStorage.LoadRememberedUsername();

            _loginView.SetRememberedUsername(rememberedUsername);
        }

        private async Task LoadNewsAsync()
        {
            try
            {
                var newsService = new NewsService();

                var newsFromApi =
                    await newsService.GetNewsAsync(
                        AppConfig.NewsUrl);

                News.Clear();

                foreach (var item in newsFromApi)
                {
                    News.Add(
                        new NewsItem(
                            item.Title,
                            item.Description,
                            item.Date,
                            item.Type));
                }
            }
            catch
            {
            }
        }

        private void SetStatus(
            string label,
            double percent)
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

                SetStatus(
                    "INICIALIZANDO...",
                    0);

                SizeLabel.Text = "";
                SpeedLabel.Text = "";
                EtaLabel.Text = "";

                var healthService =
                    new HealthService();

                bool serverOnline =
                    await healthService.IsServerOnlineAsync(
                        AppConfig.HealthUrl);

                if (!serverOnline)
                {
                    SetStatus(
                        "SERVIDOR EM MANUTENÇÃO",
                        0);

                    PlayButton.Content =
                        "EM MANUTENÇÃO";

                    PlayButton.IsEnabled = true;

                    return;
                }

                SetStatus(
                    "VERIFICANDO ARQUIVOS...",
                    10);

                var manifestService =
                    new ChunkManifestService();

                _manifest =
                    await manifestService.GetManifestAsync(
                        AppConfig.ManifestUrl);

                var comparisonService =
                    new ChunkComparisonService();

                string baseDir =
                    AppDomain.CurrentDomain.BaseDirectory;

                _pendingChunks =
                    comparisonService.GetChunksNeedingDownload(
                        _manifest,
                        baseDir,
                        _manifest.ChunkSize);

                if (_pendingChunks.Count == 0)
                {
                    SetStatus(
                        "FINALIZADO",
                        100);

                    PlayButton.Content = "JOGAR";
                }
                else
                {
                    SetStatus(
                        "ATUALIZAÇÃO DISPONÍVEL",
                        0);

                    PlayButton.Content =
                        "ATUALIZAR";
                }

                PlayButton.IsEnabled = true;
            }
            catch (Exception ex)
            {
                SetStatus(
                    "ERRO AO VERIFICAR",
                    0);

                PlayButton.Content =
                    "TENTAR NOVAMENTE";

                PlayButton.IsEnabled = true;

                MessageBox.Show(
                    $"Erro:\n{ex.Message}",
                    "Erro");
            }
        }

        private async Task DownloadUpdatesAsync()
        {
            if (_manifest == null ||
                _pendingChunks.Count == 0)
            {
                return;
            }

            try
            {
                PlayButton.IsEnabled = false;
                PlayButton.Content = "ATUALIZANDO...";
                DownloadSection.Visibility = Visibility.Visible;

                StatusLabel.Text =
                    "BAIXANDO ATUALIZAÇÕES";

                string baseDir =
                    AppDomain.CurrentDomain.BaseDirectory;

                var progress =
                    new Progress<DownloadProgressInfo>(
                        info =>
                        {
                            double percent =
                                info.TotalBytes == 0
                                    ? 0
                                    : (double)
                                        info.BytesDownloaded /
                                        info.TotalBytes *
                                        100.0;

                            SizeLabel.Text =
                                $"{FormatBytes(info.BytesDownloaded)} / " +
                                $"{FormatBytes(info.TotalBytes)}";

                            SpeedLabel.Text =
                                $"{FormatBytes((long)info.SpeedBytesPerSecond)}/s";

                            long remainingBytes =
                                info.TotalBytes -
                                info.BytesDownloaded;

                            double secondsRemaining =
                                info.SpeedBytesPerSecond > 0
                                    ? remainingBytes /
                                      info.SpeedBytesPerSecond
                                    : 0;

                            EtaLabel.Text =
                                $"Tempo restante: {FormatTime(secondsRemaining)}";

                            double statusPercent =
                                25 +
                                (percent / 100.0) *
                                (90 - 25);

                            SetStatus(
                                "BAIXANDO ATUALIZAÇÃO...",
                                statusPercent);
                        });

                var downloadService =
                    new ChunkDownloadService();

                SetStatus(
                    "BAIXANDO ATUALIZAÇÃO...",
                    25);

                await downloadService
                    .DownloadAndApplyChunksAsync(
                        _pendingChunks,
                        _manifest,
                        baseDir,
                        progress);

                _pendingChunks.Clear();

                SetStatus(
                    "APLICANDO PATCH...",
                    95);

                await Task.Delay(300);

                SetStatus(
                    "FINALIZADO",
                    100);

                SizeLabel.Text = "";
                SpeedLabel.Text = "";
                EtaLabel.Text = "";

                PlayButton.Content = "JOGAR";
            }
            catch (Exception ex)
            {
                SetStatus(
                    "ERRO AO ATUALIZAR",
                    0);

                PlayButton.Content =
                    "TENTAR NOVAMENTE";

                MessageBox.Show(
                    $"Erro:\n{ex.Message}",
                    "Erro");
            }
            finally
            {
                PlayButton.IsEnabled = true;
                DownloadSection.Visibility = Visibility.Collapsed;
            }
        }

        private void ShowLogin()
        {
            ContentHost.Content = _loginView;

            FooterPanel.Visibility = Visibility.Collapsed;

            CloseSplash();
        }

        private void ShowDashboard()
        {
            ContentHost.Content = _dashboardView;

            FooterPanel.Visibility = Visibility.Visible;

            CloseSplash();
        }

        private void CloseSplash()
        {
            _splash?.Close();
            _splash = null;

            UpdateLayout();
            Top = (SystemParameters.PrimaryScreenHeight - ActualHeight) / 2;
            Left = (SystemParameters.PrimaryScreenWidth - ActualWidth) / 2;

            Opacity = 1;
        }

        private async void LoginView_LoginClick(
            object sender,
            RoutedEventArgs e)
        {
            string username = _loginView.Username;
            string password = _loginView.Password;

            if (string.IsNullOrEmpty(username) ||
                string.IsNullOrEmpty(password))
            {
                _loginView.ShowError("Preencha usuário e senha.");
                return;
            }

            _loginView.IsSubmitEnabled = false;
            _loginView.HideError();

            try
            {
                var authService =
                    new AuthService();

                string token =
                    await authService.LoginAsync(
                        username,
                        password);

                var tokenStorage =
                    new TokenStorageService();

                _tokenFilePath =
                    tokenStorage.SaveTokenToTempFile(
                        token);

                _currentToken = token;

                if (_loginView.RememberLogin)
                {
                    tokenStorage.SavePersistentToken(token);
                    tokenStorage.SaveRememberedUsername(username);
                }
                else
                {
                    tokenStorage.DeletePersistentToken();
                    tokenStorage.DeleteRememberedUsername();
                }

                ShowDashboard();

                AppHeader.SetLoggedIn(true);

                StartSessionCheckTimer();

                await CheckForUpdatesAsync();
            }
            catch (AuthException ex)
            {
                _loginView.ShowError(ex.Message);
            }
            catch (Exception)
            {
                _loginView.ShowError("Não foi possível conectar ao servidor.");
            }
            finally
            {
                _loginView.IsSubmitEnabled = true;
            }
        }

        private async void PlayButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_pendingChunks.Count > 0)
            {
                await DownloadUpdatesAsync();
                return;
            }

            if (string.IsNullOrEmpty(_tokenFilePath))
            {
                ShowLogin();
                return;
            }

            string baseDir =
                AppDomain.CurrentDomain.BaseDirectory;

            string gamePath =
                Path.Combine(
                    baseDir,
                    AppConfig.GameExecutableName);

            if (!File.Exists(gamePath))
            {
                MessageBox.Show(
                    $"Executável do jogo não encontrado:\n{gamePath}",
                    "Erro",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                return;
            }

            try
            {
                PlayButton.IsEnabled =
                    false;

                PlayButton.Content =
                    "INICIANDO...";

                Process.Start(
                    new ProcessStartInfo(gamePath)
                    {
                        UseShellExecute = true,

                        WorkingDirectory =
                            baseDir,

                        Arguments =
                            $"-authTokenFile=\"{_tokenFilePath}\""
                    });

                await Task.Delay(1500);

                Close();
            }
            catch (Exception ex)
            {
                PlayButton.IsEnabled =
                    true;

                PlayButton.Content =
                    "JOGAR";

                MessageBox.Show(
                    $"Não foi possível iniciar o jogo:\n{ex.Message}",
                    "Erro",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private static string FormatBytes(
            long bytes)
        {
            string[] units =
            {
                "B",
                "KB",
                "MB",
                "GB"
            };

            double size = bytes;

            int unitIndex = 0;

            while (
                size >= 1024 &&
                unitIndex < units.Length - 1)
            {
                size /= 1024;
                unitIndex++;
            }

            return $"{size:0.##} {units[unitIndex]}";
        }

        private static string FormatTime(
            double seconds)
        {
            var ts =
                TimeSpan.FromSeconds(
                    Math.Max(seconds, 0));

            return ts.ToString(
                ts.TotalHours >= 1
                    ? @"hh\:mm\:ss"
                    : @"mm\:ss");
        }

        private void AppHeader_LogoutClick(
            object sender,
            RoutedEventArgs e)
        {
            Logout();
        }

        private void Logout(string? reasonMessage = null)
        {
            StopSessionCheckTimer();

            var tokenStorage = new TokenStorageService();

            tokenStorage.DeletePersistentToken();

            if (!string.IsNullOrEmpty(_tokenFilePath) && File.Exists(_tokenFilePath))
            {
                try { File.Delete(_tokenFilePath); }
                catch { }
            }

            _tokenFilePath = null;
            _currentToken = null;
            _pendingChunks.Clear();

            _loginView.ClearFields();

            PrefillRememberedLogin();

            PlayButton.Content = "ENTRAR";
            PlayButton.IsEnabled = false;

            SetStatus("", 0);
            SizeLabel.Text = "";
            SpeedLabel.Text = "";
            EtaLabel.Text = "";

            AppHeader.SetLoggedIn(false);

            ShowLogin();

            if (!string.IsNullOrEmpty(reasonMessage))
            {
                MessageBox.Show(
                    reasonMessage,
                    "Sessão encerrada",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }

    }

    public class NewsItem
    {
        public string Title { get; }

        public string Description { get; }

        public string Date { get; }

        public string Type { get; }

        public string TagLabel { get; }

        public Brush TagBrush { get; }

        public NewsItem(
            string title,
            string description,
            string date,
            string type)
        {
            Title = title;
            Description = description;
            Date = date;
            Type = type;

            (TagLabel, TagBrush) = (type ?? "").Trim().ToLowerInvariant() switch
            {
                "atualizacao" or "atualização" or "update" =>
                    ("ATUALIZAÇÃO", new SolidColorBrush(Color.FromRgb(0x5F, 0xA8, 0xD3))),
                "evento" or "event" =>
                    ("EVENTO", new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50))),
                _ =>
                    ("INFORMATIVO", new SolidColorBrush(Color.FromRgb(0xE0, 0x5A, 0x5A))),
            };
        }
    }
}
