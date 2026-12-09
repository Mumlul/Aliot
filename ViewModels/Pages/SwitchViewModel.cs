using System.Collections.ObjectModel;
using Aliot.Models;
using Aliot.Services;

namespace Aliot.ViewModels.Pages;

public class SwitchViewModel : ViewModelBase
{
    private readonly ICompoundStore _store;
    
    public ObservableCollection<CompoundViewModel> CompoundViewModels { get; } = [];
    public ObservableCollection<CompoundEntry> Compounds { get; set; } = [];
    public ObservableCollection<SwitchEntry> Switches { get; set; } = [];

    
    //надо добавввить код котороый будет искать через arp -a 
    
    public SwitchViewModel(ICompoundStore store)
    {
        _store = store;
        Compounds =_store.Compounds;
        Switches = _store.Switches;
    }
    
}