using System;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Logging;

namespace Aliot.Services.Logging;

public sealed class FileLoggerProvider : ILoggerProvider
{
    private const int KeepDays = 14;
    private readonly string _folder;
    private readonly object _lock = new();
    private StreamWriter? _writer;
    private DateTime _day;
    private bool _disposed;

    public FileLoggerProvider(string folder)
    {
        _folder = folder;
        Directory.CreateDirectory(folder);
        CleanupOldLogs(DateTime.Now.Date);
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    public void Dispose()
    {
        lock (_lock)
        {
            if (_disposed) return;
            _disposed = true;
            _writer?.Dispose();
            _writer = null;
        }
    }

    internal void Write(LogLevel logLevel, string category, string message, Exception? ex)
    {
        var now = DateTime.Now;
        var line = $"{now:yyyy-MM-dd HH:mm:ss.fff} [{logLevel}] {category}: {message}";
        if (ex is not null)
            line += Environment.NewLine + ex;

        lock (_lock)
        {
            if (_disposed) return;
            var writer = GetWriter(now);
            writer.WriteLine(line);
            writer.Flush();
        }
    }

    private StreamWriter GetWriter(DateTime now)
    {
        if (_writer is not null && _day == now.Date) return _writer;

        _writer?.Dispose();
        _day = now.Date;
        var path = Path.Combine(_folder, $"{_day:yyyy-MM-dd}.log");
        _writer = new StreamWriter(new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
        {
            AutoFlush = true
        };
        CleanupOldLogs(_day);
        return _writer;
    }

    private void CleanupOldLogs(DateTime today)
    {
        var cutoff = today.AddDays(-KeepDays + 1);
        foreach (var file in Directory.EnumerateFiles(_folder, "*.log"))
        {
            var name = Path.GetFileNameWithoutExtension(file);
            if (DateTime.TryParseExact(name, "yyyy-MM-dd", null,
                    System.Globalization.DateTimeStyles.None, out var date) && date.Date < cutoff)
            {
                try { File.Delete(file); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    private sealed class FileLogger(FileLoggerProvider provider, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
                provider.Write(logLevel, category, formatter(state, exception), exception);
        }
    }
}
