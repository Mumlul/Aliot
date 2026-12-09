using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using Aliot.Models;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;

namespace Aliot.Services;

public interface ICompoundStore : IReactiveObject
{
    ObservableCollection<CompoundEntry> Compounds { get; }
    ObservableCollection<ServerEntry> Servers { get; }
    ObservableCollection<TsnEntry> Tsns { get; }
    ObservableCollection<MonitorEntry> Monitors { get; }
    public ObservableCollection<KpuEntry> Kpus { get; } 
    public ObservableCollection<SwitchEntry> Switches { get; }
    CompoundEntry? SelectedCompound { get; set; }
    void SetCompounds(IReadOnlyList<CompoundEntry> compounds);
    void RefreshDevicePages();
}


public sealed class CompoundStore : ReactiveObject, ICompoundStore
{
    public ObservableCollection<CompoundEntry> Compounds { get; } = [];
    public ObservableCollection<ServerEntry> Servers { get; } = [];
    public ObservableCollection<TsnEntry> Tsns { get; } = [];
    public ObservableCollection<MonitorEntry> Monitors { get; } = [];
    public ObservableCollection<KpuEntry> Kpus { get; } = [];
    public ObservableCollection<SwitchEntry> Switches { get; } = [];

    [Reactive]
    public CompoundEntry? SelectedCompound { get; set; }

    public CompoundStore()
    {
        Compounds.CollectionChanged += OnCompoundsChanged;
    }

    private void OnCompoundsChanged(
        object? sender,
        NotifyCollectionChangedEventArgs e)
    {
        RefreshDevicePages();

        if (e.NewItems is not null)
        {
            foreach (CompoundEntry compound in e.NewItems)
                compound.Devices.CollectionChanged += OnDevicesChanged;
        }

        if (e.OldItems is not null)
        {
            foreach (CompoundEntry compound in e.OldItems)
                compound.Devices.CollectionChanged -= OnDevicesChanged;
        }

        RefreshDevicePages();
    }

    private void OnDevicesChanged(
        object? sender,
        NotifyCollectionChangedEventArgs e)
    {
        RefreshDevicePages();
    }

    public void SetCompounds(IReadOnlyList<CompoundEntry> compounds)
    {
        Compounds.Clear();

        foreach (var compound in compounds)
            Compounds.Add(compound);

        SelectedCompound = Compounds.FirstOrDefault();
        RefreshDevicePages();
    }

    public void RefreshDevicePages()
    {
        ReplaceWith(Servers, Compounds.SelectMany(c => c.Servers));
        ReplaceWith(Tsns, Compounds.SelectMany(c => c.Tsns));
        ReplaceWith(Monitors, Compounds.SelectMany(c => c.Monitors));
        ReplaceWith(Kpus, Compounds.SelectMany(c => c.Kpus));
    }

    private static void ReplaceWith<T>(
        ObservableCollection<T> target,
        IEnumerable<T> items)
    {
        var list = items.ToList();

        if (target.SequenceEqual(list))
            return;

        target.Clear();

        foreach (var item in list)
            target.Add(item);
    }
}
