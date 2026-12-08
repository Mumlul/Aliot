using ReactiveUI;

namespace Aliot.ViewModels;

public abstract class ViewModelBase : ReactiveObject
{
}

public enum PageType
{
    Servers,
    Tsn,
    Monitors,
    Kpu,
    VideoRecording
}