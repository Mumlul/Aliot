using System.Collections.ObjectModel;
using Aliot.Services.Ssh;

namespace Aliot.Models;

public class DiskEntry
{
    public string Name { get; set; }
    public string? Label { get; set; }
    public string MountPoint { get; set; }
    
    public long TotalBytes { get; set; }
    public long Freebytes { get; set; }

    public double TotalGb => TotalBytes / 1024d / 1024 / 1024;
    public double FreeGb => Freebytes / 1024d / 1024 / 1024;
    public double FreePercent => TotalBytes == Freebytes ? 100 : Freebytes * 100d / TotalBytes;
    
    public int AvailableSpace { get; set; }
    
    public ObservableCollection<SmartData> SmartDatas { get; } = new();
}

public sealed record DiskCommandParameter(
    DiskEntry Disk,
    string Ip);