using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Reactive;
using System.Threading.Tasks;
using Aliot.Models;
using Aliot.Services;
using Aliot.Services.Kpu;
using Aliot.Services.Ssh;
using ReactiveUI;

namespace Aliot.ViewModels.Pages;

public class KpuViewModel : ViewModelBase
{
    private readonly IKpuService _kpuService;
    private readonly ICompoundStore _store;
    private readonly ISshConnectionFactory _ssh;

    public ObservableCollection<CompoundViewModel> CompoundViewModels { get; } = [];
    public ObservableCollection<CompoundEntry> Compounds { get; }

    public ReactiveCommand<KpuEntry, Unit> SendSoundOnKpuCommand { get; }

    public KpuViewModel(
        ICompoundStore store,
        IKpuService kpuService,
        ISshConnectionFactory ssh)
    {
        _kpuService = kpuService;
        _store = store;
        _ssh = ssh;

        Compounds = _store.Compounds;

        SendSoundOnKpuCommand =
            ReactiveCommand.CreateFromTask<KpuEntry>(SendSoundOnKpuAsync);
        
        
        _store.Compounds.CollectionChanged += OnCompoundsChanged;

        RefreshCompoundViewModels();
    }

    private async Task SendSoundOnKpuAsync(KpuEntry kpu)
    {
        await _kpuService.Beep500Async(kpu.Ip);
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
                new CompoundViewModel(compound, _ssh));
        }
    }
}