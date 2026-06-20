using System.Globalization;
using System.Text;

namespace Win10BottomMenu.Infrastructure;

public sealed class FileAppLogger : IAppLogger
{
    private const long MaximumLogSizeBytes = 1_048_576;
    private readonly Lock _syncRoot = new();
    private readonly string _logPath;

    public FileAppLogger()
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Win10BottomMenu",
            "Logs");
        _logPath = Path.Combine(directory, "application.log");
    }

    public void LogError(string message, Exception exception)
    {
        try
        {
            lock (_syncRoot)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_logPath)!);
                RotateIfNecessary();
                var entry = string.Create(CultureInfo.InvariantCulture,
                    $"{DateTimeOffset.Now:O} [ERROR] {message}{Environment.NewLine}{exception}{Environment.NewLine}");
                File.AppendAllText(_logPath, entry, new UTF8Encoding(false));
            }
        }
        catch (Exception loggingException) when (
            loggingException is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // Logging must never terminate the tray process.
        }
    }

    private void RotateIfNecessary()
    {
        var logFile = new FileInfo(_logPath);
        if (logFile.Exists && logFile.Length >= MaximumLogSizeBytes)
        {
            File.Move(_logPath, _logPath + ".previous", true);
        }
    }
}
