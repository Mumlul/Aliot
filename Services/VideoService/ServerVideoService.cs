using System;
using System.Threading;
using System.Threading.Tasks;
using Aliot.Models;
using Aliot.Services.Ssh;

namespace Aliot.Services.VideoService;

public sealed class ServerVideoService : IVideoService
{
    public async Task<bool> CheckVideoServiceAsync(
        ISshConnectionService ssh,
        CancellationToken ct = default)
    {
        const string command = """
                               $process = Get-Process -Name "VideoApplication" `
                                   -ErrorAction SilentlyContinue

                               return ($null -ne $process)
                               """;

        var result = await RemotePowerShell.RunJsonAsync<bool>(
            ssh, command, ct);

        if (result.Length != 1)
            throw new InvalidOperationException(
                "Не удалось получить состояние VideoApplication");

        return result[0];
    }

    // wagonNumber = 0: все вагоны на сервере.
    public async Task<VideoFolderInfo> CheckVideoFolderAsync(
        ISshConnectionService ssh, int wagonNumber, CancellationToken ct = default)
    {
        if (wagonNumber < 0)
            throw new ArgumentOutOfRangeException(nameof(wagonNumber));

        string command = $$"""
            $root = 'D:\Video'
            $wagonNumber = {{wagonNumber}}
            if (-not (Test-Path -LiteralPath $root -PathType Container)) {
                throw "Recording folder not found: $root"
            }
            $extensions = @('.mp4', '.avi', '.mkv', '.ts')
            foreach ($wagon in (Get-ChildItem -LiteralPath $root -Directory | Sort-Object Name)) {
                if ($wagonNumber -gt 0 -and $wagon.Name -ne [string]$wagonNumber) { continue }
                foreach ($camera in (Get-ChildItem -LiteralPath $wagon.FullName -Directory | Sort-Object Name)) {
                    $count = [long]0
                    $videos = [long]0
                    $bytes = [long]0
                    $oldest = $null
                    $newest = $null
                    $videoNewest = $null
                    Get-ChildItem -LiteralPath $camera.FullName -File -Recurse -Force | ForEach-Object {
                        $count++
                        $bytes += $_.Length
                        $time = $_.LastWriteTimeUtc
                        if ($null -eq $oldest -or $time -lt $oldest) { $oldest = $time }
                        if ($null -eq $newest -or $time -gt $newest) { $newest = $time }
                        if ($extensions -contains $_.Extension) {
                            $videos++
                            if ($null -eq $videoNewest -or $time -gt $videoNewest) { $videoNewest = $time }
                        }
                    }
                    $age = $null
                    if ($null -ne $videoNewest) {
                        $age = [long][Math]::Floor(([DateTime]::UtcNow - $videoNewest).TotalSeconds)
                    }
                    [PSCustomObject]@{
                        Name = $camera.Name
                        Wagon = $wagon.Name
                        Path = $camera.FullName
                        FilesCount = $count
                        VideoCount = $videos
                        SizeBytes = $bytes
                        DurationSeconds = $videos * 60
                        OldestFile = if ($null -ne $oldest) { $oldest.ToString('o') } else { $null }
                        NewestFile = if ($null -ne $newest) { $newest.ToString('o') } else { $null }
                        LastWriteAgeSeconds = $age
                    }
                }
            }
            """;

        var cameras = await RemotePowerShell.RunJsonAsync<CameraVideoInfo>(
            ssh, command, ct, TimeSpan.FromMinutes(3));

        var result = new VideoFolderInfo { DiskPath = @"D:\Video" };
        foreach (var camera in cameras)
        {
            camera.OldestFile = camera.OldestFile?.ToLocalTime();
            camera.NewestFile = camera.NewestFile?.ToLocalTime();
            result.Cameras.Add(camera);
        }
        return result;
    }
}
