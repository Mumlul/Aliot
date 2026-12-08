using System;

namespace Aliot.Services.Ssh;

public static class RemotePowerShellCommands
{
    public static string GetExecutableVersion(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Путь к EXE не задан", nameof(path));

        var escapedPath = path.Replace(
            "'", "''", StringComparison.Ordinal);

        return $$"""
                 $path = '{{escapedPath}}'

                 if (Test-Path -LiteralPath $path -PathType Leaf) {
                     $file = Get-Item -LiteralPath $path
                     $version = $file.VersionInfo
                 
                     [PSCustomObject]@{
                         Exists = $true
                         FileVersion = $version.FileVersion
                         ProductVersion = $version.ProductVersion
                         LastWriteTime = $file.LastWriteTime.ToString('o')
                     }
                 }
                 else {
                     [PSCustomObject]@{
                         Exists = $false
                     }
                 }
                 """;
    }
    
   
    public static string GetSmartData(string diskName)
    {
        var escapedName = diskName.Replace(
            "'", "''", StringComparison.Ordinal);

        return $$"""
                 $diskName = '{{escapedName}}'

                 $logical = Get-CimInstance Win32_LogicalDisk |
                     Where-Object { $_.DeviceID -eq $diskName }

                 $partitions = $logical |
                     Get-CimAssociatedInstance `
                         -Association Win32_LogicalDiskToPartition

                 $physicalDisks = $partitions |
                     Get-CimAssociatedInstance `
                         -Association Win32_DiskDriveToDiskPartition |
                     Sort-Object DeviceID -Unique

                 $smartDisks = Get-CimInstance `
                     -Namespace root\wmi `
                     -ClassName MSStorageDriver_FailurePredictData

                 foreach ($physical in $physicalDisks) {
                 
                     $smart = $smartDisks |
                         Where-Object {
                             ($_.InstanceName -replace '_\d+$', '') `
                                 -eq $physical.PNPDeviceID
                         } |
                         Select-Object -First 1
                 
                     if (-not $smart) { continue }
                 
                     $data = $smart.VendorSpecific
                     $attributes = @{}
                 
                     for ($i = 0; $i -lt 30; $i++) {
                 
                         $offset = 2 + ($i * 12)
                         $id = [int]$data[$offset]
                 
                         if ($id -notin @(9, 12, 177, 241)) {
                             continue
                         }
                 
                         $rawValue = [uint64]0
                 
                         for ($j = 0; $j -lt 6; $j++) {
                             $rawValue += (
                                 [uint64]$data[$offset + 5 + $j] `
                                     -shl (8 * $j)
                             )
                         }
                 
                         $attributes[$id] = $rawValue
                     }
                 
                     [PSCustomObject]@{
                         PowerOnHours      = $attributes[9]
                         PowerCycleCount   = $attributes[12]
                         WearLevelingCount = $attributes[177]
                         TotalWrittenRaw   = $attributes[241]
                     }
                 }
                 """;
    }

}

public sealed class RemoteExecutableVersion
{
    public bool Exists { get; set; }

    public string? FileVersion { get; set; }

    public string? ProductVersion { get; set; }

    public string? LastWriteTime { get; set; }
}

public sealed class SmartData
{
    public ulong? PowerOnHours { get; set; }
    public ulong? PowerCycleCount { get; set; }
    public ulong? WearLevelingCount { get; set; }
    public ulong? TotalWrittenRaw { get; set; }

    public double? TotalWrittenGb =>
        TotalWrittenRaw * 512.0 / 1_000_000_000;

    public double? TotalWrittenTb =>
        TotalWrittenRaw * 512.0 / 1_000_000_000_000;
}