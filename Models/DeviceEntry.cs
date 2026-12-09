using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Aliot.Services.Devices;
using Aliot.Helpers;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;

namespace Aliot.Models;

public enum DeviceType
{
    Server,
    Tsn,
    Monitor,
    Kpu,
    Switch,
    Camera,
    Unknown
}

public interface IDeviceEntry
{
    public string Name { get; set; }
    public string Mac { get; set; }
    public string Ip { get; set; }
    public DeviceType Type { get; }
    public string? Version { get; set; }
    public int? Number { get; set; }
    
    public ObservableCollection<DiskEntry> Disks { get; set; }
}

public abstract class DeviceEntryBase : ReactiveObject,IDeviceEntry
{
    protected DeviceEntryBase()
    {
        Disks.CollectionChanged += (_, _) => this.RaisePropertyChanged(nameof(IsWriteOnServer));
    }
    
    public string Name { get; set; } = string.Empty;
    public string Mac { get; set; }= string.Empty;
    public string Ip { get; set; }= string.Empty;
    
    private string? _version;

    public string? Version
    {
        get => _version;
        set => this.RaiseAndSetIfChanged(ref _version, value);
    }
    public int? Number { get; set; }
    public int MemorySize { get; set; }
    
    public abstract DeviceType Type { get; }
    public ObservableCollection<DiskEntry> Disks { get; set; } = [];
    
    public bool IsWriteOnServer => Disks.Any(d =>
        string.Equals(d.Name?.TrimEnd(':'), "D", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(d.Name?.TrimEnd(':'), "E", StringComparison.OrdinalIgnoreCase));
    
    [Reactive]
    public string VideoServiceStatus { get; set; } = "Не проверено";

    [Reactive]
    public string VideoDiskPath { get; set; } = string.Empty;

    [Reactive]
    public string VideoFolderStatus { get; set; } = "Не проверено";

    public ObservableCollection<CameraVideoInfo>
        Cameras { get; } = [];

    [Reactive]
    public CameraVideoInfo? SelectedCamera { get; set; }
}

public sealed class EthernetAdapter
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string AddressIpv4 { get; set; } = string.Empty;
    public string Mask { get; set; } = string.Empty;
    public string DhcpEnable { get; set; } = string.Empty;
    public string Mac { get; set; } = string.Empty;
}

public sealed class ServerEntry : DeviceEntryBase
{
    public override DeviceType Type => DeviceType.Server;
    public ObservableCollection<EthernetAdapter> Adapters { get; set; } = [];
    [Reactive] public bool IsDiskAnalysisCompleted { get; set; }
    public bool IsHead { get; set; }

    public string RecordingServerName => IsHead ? "Головной сервер" : "Сервер";

    public string VideoRecordingDescription => !IsDiskAnalysisCompleted
        ? "Место записи не определено"
        : IsWriteOnServer ? "Запись на сервер" : "Запись на ТСН";

    public ServerEntry()
    {
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(IsDiskAnalysisCompleted) ||
                e.PropertyName == nameof(IsWriteOnServer))
                this.RaisePropertyChanged(nameof(VideoRecordingDescription));
        };
    }
    
    private string? _executableLastWriteTime;

    public string? ExecutableLastWriteTime
    {
        get => _executableLastWriteTime;
        set => this.RaiseAndSetIfChanged(ref _executableLastWriteTime, value);
    }

    private string? _installContent;
    
    public string? InstallContent
    {
        get => _installContent;
        set => this.RaiseAndSetIfChanged(ref _installContent, value);
    }

    private string? _versionContentUpdate;
    
    public string? VersionContentUpdate
    {
        get=>_versionContentUpdate;
        set => this.RaiseAndSetIfChanged(ref _versionContentUpdate, value);
    }
    
    [Reactive]
    public IReadOnlyList<IReadOnlyDictionary<string, object?>> Configurations
    { get; set; } = [];
}

#region Tsn

public sealed class TsnEntry : DeviceEntryBase
{
    public override DeviceType Type => DeviceType.Tsn;

    [Reactive]
    public int? WagonNumber { get; set; }

    public ObservableCollection<TsnConfigParameter>
        Parameters { get; set; } = [];


    
    
}

public sealed record TsnConfigParameter(string Key, string Value);


#endregion

#region Kpu

public sealed class KpuEntry : DeviceEntryBase
{
    public override DeviceType Type => DeviceType.Kpu;
}

#endregion

#region Camera

public sealed class CameraEntry : DeviceEntryBase
{
    public override DeviceType Type => DeviceType.Camera;
}

#endregion

#region  Switch

public sealed class SwitchEntry : DeviceEntryBase
{
    public override DeviceType Type => DeviceType.Switch;
    public ObservableCollection<PortEntry> Ports { get; } = []; 
    
    [Reactive] public SwitchType SwitchVersion { get; set; }
    
    [Reactive] public string SwitchVersionName => SwitchVersion.ToString();
}

public sealed record PortEntry(string Name, int Speed);

public enum SwitchType
{
    [Description("Коммутатор 5")]
    Type5,
    [Description("Коммутатор 6")]
    Type6
}

#endregion



public sealed class MonitorEntry : DeviceEntryBase
{
    public override DeviceType Type => DeviceType.Monitor;
}

