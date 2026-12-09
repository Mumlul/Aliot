
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using Aliot.Models;
using Aliot.Services.Ssh;
using ReactiveUI;

namespace Aliot.ViewModels.Pages;

public sealed class CompoundViewModel : ViewModelBase
{
    private readonly ISshConnectionFactory _sshFactory;

    public CompoundEntry Compound { get; }

    public string TypeDescription => Compound.TypeDescription;
    public string TrainNumber => Compound.TrainNumber;

    public CompoundVideo VideoRecordingType =>
        Compound.VideoRecordingType;

    public string VideoRecordingDescription =>
        Compound.VideoRecordingDescription;

    public ObservableCollection<DeviceViewModel> Servers { get; } = [];
    public ObservableCollection<DeviceViewModel> Tsns { get; } = [];
    public ObservableCollection<DeviceViewModel> Kpus { get; } = [];
    public ObservableCollection<DeviceViewModel> Switches { get; } = [];

    public CompoundViewModel(
        CompoundEntry compound,
        ISshConnectionFactory sshFactory)
    {
        Compound = compound;
        _sshFactory = sshFactory;

        compound.Servers.CollectionChanged += OnServersChanged;
        compound.Tsns.CollectionChanged += OnTsnsChanged;
        compound.Kpus.CollectionChanged += OnKpusChanged;

        compound.PropertyChanged += OnCompoundPropertyChanged;

        RefreshServers();
        RefreshTsns();
        RefreshKpus();
    }

    private void OnCompoundPropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(CompoundEntry.VideoRecordingType):
                this.RaisePropertyChanged(nameof(VideoRecordingType));
                this.RaisePropertyChanged(nameof(VideoRecordingDescription));
                break;

            case nameof(CompoundEntry.Type):
                this.RaisePropertyChanged(nameof(TypeDescription));
                break;

            case nameof(CompoundEntry.TrainNumber):
                this.RaisePropertyChanged(nameof(TrainNumber));
                break;
        }
    }

    private void OnServersChanged(
        object? sender,
        NotifyCollectionChangedEventArgs e)
    {
        RefreshServers();
    }

    private void OnTsnsChanged(
        object? sender,
        NotifyCollectionChangedEventArgs e)
    {
        RefreshTsns();
    }

    private void OnKpusChanged(
        object? sender,
        NotifyCollectionChangedEventArgs e)
    {
        RefreshKpus();
    }

    private void RefreshServers()
    {
        Servers.Clear();

        foreach (var server in Compound.Servers)
            Servers.Add(new DeviceViewModel(server, _sshFactory));
    }

    private void RefreshTsns()
    {
        Tsns.Clear();

        foreach (var tsn in Compound.Tsns)
            Tsns.Add(new DeviceViewModel(tsn, _sshFactory));
    }

    private void RefreshKpus()
    {
        Kpus.Clear();

        foreach (var kpu in Compound.Kpus)
            Kpus.Add(new DeviceViewModel(kpu, _sshFactory));
    }
}
