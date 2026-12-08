
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive;
using System.Threading;
using System.Threading.Tasks;
using Aliot.Models;
using Aliot.Services;
using Aliot.Services.Ssh;
using Aliot.Services.VideoService;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;

namespace Aliot.ViewModels.Pages;

public sealed class VideoRecordingViewModel : ViewModelBase
{
    private readonly ICompoundStore _store;
    private readonly IServiceProvider _serviceProvider;
    private readonly ISshConnectionFactory _sshFactory;
    private readonly ILogger<VideoRecordingViewModel> _logger;
    private readonly IVideoService _video;

    public ObservableCollection<CompoundEntry> Compounds =>
        _store.Compounds;

    public VideoRecordingViewModel(ICompoundStore store)
    {
        _store = store;
    }
}
