using System.Collections.ObjectModel;
using Aliot.Models;
using Aliot.Services;

namespace Aliot.ViewModels.Pages;

public sealed class MonitorsViewModel : ViewModelBase
{
    public ObservableCollection<MonitorEntry> Monitors { get; }

    public MonitorsViewModel(ICompoundStore store)
    {
        Monitors = store.Monitors;
    }
}
