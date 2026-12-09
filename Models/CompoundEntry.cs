using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Collections.Specialized;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices.JavaScript;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;

namespace Aliot.Models;

public enum CompoundType
{
    [Description("ЭС2Г")]
    type1,
    [Description("ЭС2ГП")]
    type2,
    [Description("ЭС1П")]
    type3,
    [Description("ЭС104")]
    type4,
    [Description("ЭС105")]
    type5,
    [Description("ЭС1")]
    type6,
    [Description("Не выбран")]
    type7,
    
}

public enum CompoundVideo
{
    [Description("Не определено")]
    Unknown,

    [Description("Запись на сервер")]
    Server,

    [Description("Запись на ТСН")]
    Tsn,

    [Description("Смешанная запись")]
    Mixed
}

public record CompoundTypeOption(
    CompoundType Value,
    string Name);

public static class EnumExtensions
{
    public static string GetDescription(this Enum value)
    {
        var field = value.GetType().GetField(value.ToString());

        return field?
            .GetCustomAttribute<DescriptionAttribute>()?
            .Description ?? value.ToString();
    }
}


public sealed class CompoundEntry : ReactiveObject
{
    public Guid Id { get; } = Guid.NewGuid();

    [Reactive]
    public CompoundVideo VideoRecordingType { get; set; }
        = CompoundVideo.Unknown;

    public string VideoRecordingDescription =>
        VideoRecordingType.GetDescription(); 
    [Reactive] public CompoundType Type { get; set; }
    [Reactive] public string TrainNumber { get; set; } = string.Empty;
    [Reactive] public ServerEntry HeadServer { get; set; } = null!;
    [Reactive] public ServerEntry TailServer { get; set; } = null!;

    // Единственный источник устройств
    public ObservableCollection<IDeviceEntry> Devices { get; } = [];

    public ObservableCollection<ServerEntry> Servers { get; } = [];
    public ObservableCollection<TsnEntry> Tsns { get; } = [];
    public ObservableCollection<MonitorEntry> Monitors { get; } = [];
    public ObservableCollection<KpuEntry> Kpus { get; } = [];
    public ObservableCollection<SwitchEntry> Switches { get; } = [];
    
    public bool IsRecordingOnServer =>
        VideoRecordingType == CompoundVideo.Server;

    public bool IsRecordingOnTsn =>
        VideoRecordingType == CompoundVideo.Tsn;

    public string TypeDescription => Type.GetDescription();

    private readonly HashSet<ServerEntry> _observedServers = new();

    public CompoundEntry()
    {
        Servers.CollectionChanged += OnServersChanged;
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Type))
                this.RaisePropertyChanged(nameof(TypeDescription));
        };
        Devices.CollectionChanged += (_, _) =>
        {
            RefreshDeviceCollections();
        };

        RefreshDeviceCollections();
    }

    private void RefreshDeviceCollections()
    {
        ReplaceWith(Servers, Devices.OfType<ServerEntry>());
        ReplaceWith(Tsns, Devices.OfType<TsnEntry>());
        ReplaceWith(Monitors, Devices.OfType<MonitorEntry>());
        ReplaceWith(Kpus, Devices.OfType<KpuEntry>());
    }
    
    private void OnServersChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var server in _observedServers.Where(s => !Servers.Contains(s)).ToList())
        {
            server.PropertyChanged -= OnServerPropertyChanged;
            _observedServers.Remove(server);
        }

        foreach (var server in Servers)
        {
            if (_observedServers.Add(server))
                server.PropertyChanged += OnServerPropertyChanged;
        }

        UpdateVideoRecordingType();
    }

    private void OnServerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ServerEntry.IsDiskAnalysisCompleted) ||
            e.PropertyName == nameof(ServerEntry.IsWriteOnServer))
            UpdateVideoRecordingType();
    }

    public void UpdateVideoRecordingType()
    {
        if (Servers.Count == 0 ||
            Servers.Any(s => !s.IsDiskAnalysisCompleted))
        {
            VideoRecordingType = CompoundVideo.Unknown;
        }
        else if (Servers.All(s => s.IsWriteOnServer))
        {
            VideoRecordingType = CompoundVideo.Server;
        }
        else if (Servers.All(s => !s.IsWriteOnServer))
        {
            VideoRecordingType = CompoundVideo.Tsn;
        }
        else
        {
            VideoRecordingType = CompoundVideo.Mixed;
        }
        
        this.RaisePropertyChanged(nameof(VideoRecordingDescription));
        this.RaisePropertyChanged(nameof(IsRecordingOnServer));
        this.RaisePropertyChanged(nameof(IsRecordingOnTsn));
    }

    private static void ReplaceWith<T>(
        ObservableCollection<T> target,
        IEnumerable<T> source)
    {
        var items = source.ToList();

        if (target.SequenceEqual(items))
            return;

        target.Clear();

        foreach (var item in items)
            target.Add(item);
    }
}
