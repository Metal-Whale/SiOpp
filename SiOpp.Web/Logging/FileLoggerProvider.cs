namespace SiOpp.Web.Logging;

/// <summary>
/// A small, reusable logging provider that appends log entries to a daily text file
/// (for example logs\siopp-20261211.log). It plugs into the standard .NET logging system,
/// so every ILogger in the app writes here without any changes to the calling code.
/// Writing is serialized with a lock, and a logging failure never crashes the app.
/// </summary>
public sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly string _directory;
    private readonly object _writeLock = new();

    /// <summary>Creates the provider and makes sure the log folder exists.</summary>
    /// <param name="directory">Folder for the log files.</param>
    /// <param name="minimumLevel">Lowest level written, for example Warning.</param>
    public FileLoggerProvider(string directory, LogLevel minimumLevel)
    {
        _directory = directory;
        MinimumLevel = minimumLevel;

        try
        {
            Directory.CreateDirectory(directory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // If the folder can't be created, writes are skipped; console logging still works.
        }
    }

    /// <summary>Lowest level written to the file.</summary>
    public LogLevel MinimumLevel { get; }

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    /// <inheritdoc />
    public void Dispose()
    {
        // Nothing to release: each write opens and closes the file.
    }

    /// <summary>Appends one entry to today's log file.</summary>
    internal void Write(string entry)
    {
        var path = Path.Combine(_directory, $"siopp-{DateTime.Now:yyyyMMdd}.log");
        lock (_writeLock)
        {
            try
            {
                File.AppendAllText(path, entry + Environment.NewLine);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Never let a logging problem break the application.
            }
        }
    }

    /// <summary>The logger handed to each category (class) that logs.</summary>
    private sealed class FileLogger : ILogger
    {
        private readonly FileLoggerProvider _provider;
        private readonly string _category;

        public FileLogger(FileLoggerProvider provider, string category)
        {
            _provider = provider;
            _category = category;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) =>
            logLevel != LogLevel.None && logLevel >= _provider.MinimumLevel;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            var entry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{logLevel}] {_category}: {formatter(state, exception)}";
            if (exception is not null)
            {
                entry += Environment.NewLine + exception;
            }

            _provider.Write(entry);
        }
    }
}
