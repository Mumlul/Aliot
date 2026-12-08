using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Reactive;
using Aliot.Models;
using Aliot.Services;
using Aliot.Services.Ssh;
using ReactiveUI;

namespace Aliot.ViewModels.Pages;

public sealed class ServersViewModel : ViewModelBase
{
    private readonly ISshConnectionFactory _sshFactory;
    private readonly ICompoundStore _store;

    public ObservableCollection<CompoundViewModel> CompoundViewModels { get; } = [];

    public ObservableCollection<CompoundEntry> Compounds { get; }

    public ObservableCollection<ServerEntry> Servers { get; }

    public ReactiveCommand<IDeviceEntry, Unit> OpenExplorerCommand { get; }

    public ServersViewModel(
        ICompoundStore store,
        IWindowService windowService,
        ISshConnectionFactory sshFactory)
    {
        _store = store;
        _sshFactory = sshFactory;

        Compounds = store.Compounds;
        Servers = store.Servers;

        OpenExplorerCommand =
            ReactiveCommand.Create<IDeviceEntry>(
                windowService.ShowExplorer);

        _store.Compounds.CollectionChanged += OnCompoundsChanged;

        RefreshCompoundViewModels();
    }

    private void OnCompoundsChanged(
        object? sender,
        NotifyCollectionChangedEventArgs e)
    {
        RefreshCompoundViewModels();
    }

    private void RefreshCompoundViewModels()
    {
        CompoundViewModels.Clear();

        foreach (var compound in _store.Compounds)
        {
            CompoundViewModels.Add(
                new CompoundViewModel(compound, _sshFactory));
        }
    }
}