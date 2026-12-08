
using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Aliot.Models;
using Aliot.Services.Ssh;

namespace Aliot.Services.VideoService;

public sealed class TsnVideoService : IVideoService
{
    public async Task<bool> CheckVideoServiceAsync(
        ISshConnectionService ssh,
        CancellationToken ct = default)
    {
        const string command = "pgrep -f '[V]ideoService'";

        var result = await ssh.ExecuteASync(
            command,
            TimeSpan.FromSeconds(10),
            ct);

        return result.ExitCode switch
        {
            0 => true,
            1 => false,

            _ => throw new InvalidOperationException(result.Error)
        };
    }

    public async Task<VideoFolderInfo> CheckVideoFolderAsync(
        ISshConnectionService ssh,
        int wagonNumber,
        CancellationToken ct = default)
    {
        if (wagonNumber <= 0)
            throw new ArgumentOutOfRangeException(nameof(wagonNumber));

        var command = $$"""
            export LC_ALL=C
            wagon={{wagonNumber.ToString(CultureInfo.InvariantCulture)}}

            best_disk=""
            best_time=0

            for disk in /mnt/ssd*; do
                [ -d "$disk/$wagon" ] || continue

                name="${disk##*/}"

                echo "$name" | grep -Eq '^ssd[0-9]+$' || continue

                timestamps=$(find "$disk/$wagon" -type f \
                    \( -iname '*.mp4' -o -iname '*.avi' \
                    -o -iname '*.mkv' -o -iname '*.ts' \) \
                    -printf '%T@\n') || exit 1

                latest=$(printf '%s\n' "$timestamps" |
                    awk '$1 > max {max=$1} END {printf "%.0f", max}')

                if [ "$latest" -gt "$best_time" ]; then
                    best_time="$latest"
                    best_disk="$disk"
                fi
            done

            if [ -z "$best_disk" ]; then
                echo "No SSD with video files found for wagon $wagon" >&2
                exit 2
            fi

            printf 'DISK\t%s\n' "$best_disk"

            for camera in "$best_disk/$wagon"/*; do
                [ -d "$camera" ] || continue

                name="${camera##*/}"

                stats=$(find "$camera" -type f \
                    -printf '%s\t%T@\t%f\n') || exit 1

                now=$(date +%s)

                printf '%s\n' "$stats" |
                awk -F '\t' \
                    -v name="$name" \
                    -v path="$camera" \
                    -v now="$now" '
                    NF >= 3 {
                        files++
                        bytes += $1
                        timestamp = $2

                        if (files == 1 || timestamp < oldest)
                            oldest = timestamp

                        if (timestamp > newest)
                            newest = timestamp

                        filename = tolower($3)

                        if (filename ~ /\.(mp4|avi|mkv|ts)$/) {
                            videos++

                            if (timestamp > videoNewest)
                                videoNewest = timestamp
                        }
                    }

                    END {
                        age = videos > 0 ? now - videoNewest : -1

                        printf "CAMERA\t%s\t%s\t%d\t%d\t%.0f\t%.0f\t%.0f\t%.0f\n",
                            name,
                            path,
                            files,
                            videos,
                            bytes,
                            oldest,
                            newest,
                            age
                    }'
            done
            """;

        var result = await ssh.ExecuteASync(
            NormalizeCommand(command),
            TimeSpan.FromMinutes(3),
            ct);

        if (!result.IsSuccess)
        {
            throw new InvalidOperationException(
                $"Ошибка анализа папок видео: {result.Error}");
        }

        return ParseVideoFolder(result.Output);
    }

    private static VideoFolderInfo ParseVideoFolder(string output)
    {
        var result = new VideoFolderInfo();

        var lines = output.Split(
            '\n',
            StringSplitOptions.RemoveEmptyEntries);

        foreach (var line in lines)
        {
            var parts = line.TrimEnd('\r').Split('\t');

            if (parts[0] == "DISK" && parts.Length == 2)
            {
                result.DiskPath = parts[1];
                continue;
            }

            if (parts[0] != "CAMERA" || parts.Length != 9)
            {
                throw new FormatException(
                    $"Некорректный результат анализа: {line}");
            }

            var videoCount = ParseLong(parts[4]);

            var camera = new CameraVideoInfo
            {
                Name = parts[1],
                Path = parts[2],

                FilesCount = ParseLong(parts[3]),
                VideoCount = videoCount,
                SizeBytes = ParseLong(parts[5]),

                // Расчётная длительность:
                // один видеофайл = 60 секунд.
                DurationSeconds = videoCount * 60,

                OldestFile = ParseDate(parts[6]),
                NewestFile = ParseDate(parts[7]),

                LastWriteAgeSeconds = videoCount > 0
                    ? ParseLong(parts[8])
                    : null
            };

            result.Cameras.Add(camera);
        }

        if (string.IsNullOrWhiteSpace(result.DiskPath))
        {
            throw new InvalidOperationException(
                "Не удалось определить SSD");
        }

        return result;
    }

    private static long ParseLong(string value)
    {
        return long.Parse(
            value,
            CultureInfo.InvariantCulture);
    }

    private static DateTimeOffset? ParseDate(string value)
    {
        var seconds = ParseLong(value);

        return seconds > 0
            ? DateTimeOffset
                .FromUnixTimeSeconds(seconds)
                .ToLocalTime()
            : null;
    }

    private static string NormalizeCommand(string command)
    {
        return command
            .Replace("\r\n", "\n")
            .Replace("\r", "");
    }
}
