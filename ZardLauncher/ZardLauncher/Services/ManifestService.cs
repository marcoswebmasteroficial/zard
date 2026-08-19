namespace ZardLauncher.Services
{
    public class ManifestService
    {
        public class DownloadProgressInfo
        {
            public long BytesDownloaded { get; set; }
            public long TotalBytes { get; set; }
            public string CurrentFile { get; set; } = string.Empty;
            public double SpeedBytesPerSecond { get; set; }
        }
    }
}
