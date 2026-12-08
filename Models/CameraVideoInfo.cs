using System;

namespace Aliot.Models;

public sealed class CameraVideoInfo
{
    public string Name { get; set; } = string.Empty;

    public string? Wagon { get; set; }

    public string DisplayName => string.IsNullOrEmpty(Wagon)
        ? Name : $"Вагон {Wagon} / {Name}";

    public string Path { get; set; } = string.Empty;

    public long FilesCount { get; set; }

    public long VideoCount { get; set; }

    public long SizeBytes { get; set; }

    public long DurationSeconds { get; set; }

    public DateTimeOffset? OldestFile { get; set; }

    public DateTimeOffset? NewestFile { get; set; }

    public long? LastWriteAgeSeconds { get; set; }

    public string SizeDescription =>
        $"{SizeBytes / 1024d / 1024 / 1024:F2} ГиБ";

    public string DurationDescription
    {
        get
        {
            var duration = TimeSpan.FromSeconds(DurationSeconds);

            return $"{(long)duration.TotalHours}ч " +
                   $"{duration.Minutes}мин";
        }
    }

    public string OldestFileDescription =>
        OldestFile?.ToString("yyyy-MM-dd HH:mm:ss") ?? "Нет файлов";

    public string NewestFileDescription =>
        NewestFile?.ToString("yyyy-MM-dd HH:mm:ss") ?? "Нет файлов";

    public bool IsRecording =>
        LastWriteAgeSeconds is >= 0 and <= 120;

    public string RecordingDescription =>
        LastWriteAgeSeconds is null
            ? "Нет видеофайлов"
            : IsRecording
                ? $"Есть свежие записи ({LastWriteAgeSeconds}с)"
                : $"Нет свежих записей ({LastWriteAgeSeconds}с)";
}