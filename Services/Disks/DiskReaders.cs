using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Aliot.Models;
using Aliot.Services.Ssh;

namespace Aliot.Services.Disks;

public interface IDiskReader
{
    Task<IReadOnlyList<DiskEntry>> ReadAsync(ISshConnectionService ssh, CancellationToken ct = default);
}

public sealed class WindowsDiskReader : IDiskReader
{
    private const string Script = """
                                  $d = Get-CimInstance Win32_LogicalDisk -Filter 'DriveType=2 OR DriveType=3' |
                                       Where-Object { $_.Size } |
                                       ForEach-Object {
                                           [pscustomobject]@{
                                               Name  = $_.DeviceID
                                               Label = $_.VolumeName
                                               Total = [int64]$_.Size
                                               Free  = [int64]$_.FreeSpace
                                           }
                                       }
                                  $d
                                  """;

    private sealed record Raw(string? Name, string? Label, long Total, long Free);
    
    public async Task<IReadOnlyList<DiskEntry>> ReadAsync(ISshConnectionService ssh, CancellationToken ct = default)
    {
        var raw = await RemotePowerShell.RunJsonAsync<Raw>(ssh, Script, ct);

        return raw
            .Where(r => !string.IsNullOrWhiteSpace(r.Name))
            .Select(r => new DiskEntry
            {
                Name = r.Name!,
                Label = string.IsNullOrWhiteSpace(r.Label) ? null : r.Label,
                TotalBytes = r.Total,
                Freebytes = r.Free
            })
            .ToList();
    }
}

public sealed class LinuxDiskReader : IDiskReader
{
    public async Task<IReadOnlyList<DiskEntry>> ReadAsync(ISshConnectionService ssh, CancellationToken ct = default)
    {
        var result = await ssh.ExecuteASync("LC_ALL=C df -Pk", TimeSpan.FromSeconds(20), ct);

        if (string.IsNullOrWhiteSpace(result.Output))
            throw new InvalidOperationException($"df не вернул данных");

        return Parse(result.Output);
    }

    private static IReadOnlyList<DiskEntry> Parse(string output)
    {
        var disks = new List<DiskEntry>();
        var seen = new HashSet<string>();

        foreach (var line in output.Split('\n').Skip(1))
        {
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if(parts.Length<6)
                continue;
            var fs = parts[0];
            if(!fs.StartsWith("/dev/") || fs.StartsWith("/dev/loop"))
                continue;

            if (!long.TryParse(parts[1],out var totalKb)|| !long.TryParse(parts[3],out var freeKb)) 
                continue;
            if(!seen.Add(fs))
                continue;
            disks.Add(new DiskEntry
            {
                Name = fs,
                MountPoint = string.Join(' ',parts[5..]),
                TotalBytes = totalKb * 1024,
                Freebytes = freeKb * 1024
            });
        }
        return disks;
    }
}