
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive;
using System.Threading;
using System.Threading.Tasks;
using Aliot.Models;
using Aliot.Services;
using Aliot.Services.Analysis;
using Aliot.Services.Devices;
using Aliot.ViewModels.Pages;
using Microsoft.Extensions.Logging;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;

namespace Aliot.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly ICompoundStore _store;
    private readonly AnalysisService _analysis;
    private readonly ILogger<MainViewModel> _logger;
    private readonly IDeviceFactory _deviceFactory;

    public ObservableCollection<CompoundEntry> Compounds =>
        _store.Compounds;

    public ICompoundFactory CompoundFactory { get; }

    // Страницы

    public ServersViewModel ServersPage { get; }
    public TsnViewModel TsnPage { get; }
    public MonitorsViewModel MonitorsPage { get; }
    public KpuViewModel KpuPage { get; }
    public VideoRecordingViewModel VideoRecordingPage { get; }

    [Reactive]
    public ViewModelBase CurrentPage { get; private set; }

    [Reactive]
    public PageType SelectedPage { get; private set; }

    public bool IsServerPage =>
        SelectedPage == PageType.Servers;

    public bool IsTsnPage =>
        SelectedPage == PageType.Tsn;

    public bool IsMonitorPage =>
        SelectedPage == PageType.Monitors;

    public bool IsKpuPage =>
        SelectedPage == PageType.Kpu;

    public bool IsVideoRecordingPage =>
        SelectedPage == PageType.VideoRecording;

    [Reactive]
    public string? ErrorMessage { get; set; }

    // Ручное добавление устройств

    [Reactive]
    public bool IsAddDeviceDialogOpen { get; set; }

    [Reactive]
    public CompoundEntry? SelectedCompound { get; set; }

    [Reactive]
    public DeviceType NewDeviceType { get; set; }

    [Reactive]
    public string? NewDeviceIp { get; set; }

    public Array DeviceTypes { get; } =
        Enum.GetValues(typeof(DeviceType));

    // Команды

    public ReactiveCommand<PageType, Unit> SelectPageCommand { get; }

    public ReactiveCommand<Unit, Unit> OpenAddDeviceCommand { get; }

    public ReactiveCommand<Unit, Unit> AddDeviceCommand { get; }

    public ReactiveCommand<Unit, Unit> CloseAddDeviceCommand { get; }

    public ReactiveCommand<Unit, Unit> RefreshCurrentAnalysisCommand { get; }

    public MainViewModel(
        ICompoundStore store,
        AnalysisService analysis,
        ICompoundFactory compoundFactory,
        ServersViewModel serversPage,
        TsnViewModel tsnPage,
        MonitorsViewModel monitorsPage,
        KpuViewModel kpuPage,
        VideoRecordingViewModel videoRecordingPage,
        IDeviceFactory deviceFactory,
        ILogger<MainViewModel> logger)
    {
        _store = store;
        _analysis = analysis;
        _logger = logger;
        _deviceFactory = deviceFactory;

        CompoundFactory = compoundFactory;

        ServersPage = serversPage;
        TsnPage = tsnPage;
        MonitorsPage = monitorsPage;
        KpuPage = kpuPage;
        VideoRecordingPage = videoRecordingPage;

        CurrentPage = ServersPage;
        SelectedPage = PageType.Servers;

        // Переключение страниц

        SelectPageCommand =
            ReactiveCommand.Create<PageType>(SelectPage);

        // Обновление общего анализа

        RefreshCurrentAnalysisCommand =
            ReactiveCommand.CreateFromTask(AnalyzeAsync);

        RefreshCurrentAnalysisCommand.ThrownExceptions.Subscribe(ex =>
        {
            _logger.LogError(
                ex,
                "Необработанная ошибка обновления анализа устройств");

            ErrorMessage = ex.Message;
        });

        // Открытие окна добавления устройства

        OpenAddDeviceCommand = ReactiveCommand.Create(() =>
        {
            SelectedCompound = Compounds.FirstOrDefault();
            NewDeviceType = DeviceType.Server;
            NewDeviceIp = string.Empty;

            IsAddDeviceDialogOpen = true;
        });

        // Закрытие окна добавления устройства

        CloseAddDeviceCommand = ReactiveCommand.Create(() =>
        {
            IsAddDeviceDialogOpen = false;
        });

        AddDeviceCommand =
            ReactiveCommand.Create(AddDevice);
    }

    public async Task StartAnalysisAsync(
        IReadOnlyList<CompoundEntry> compounds,
        CancellationToken ct = default)
    {
        if (compounds.Count is < 1 or > 2)
            throw new ArgumentOutOfRangeException(nameof(compounds));

        var addresses = compounds
            .SelectMany(c => c.Servers)
            .Select(s => s.Ip.Trim())
            .ToList();

        if (addresses.Any(string.IsNullOrWhiteSpace) ||
            addresses.Distinct(StringComparer.OrdinalIgnoreCase).Count()
            != addresses.Count)
        {
            throw new ArgumentException(
                "Адреса серверов должны быть заполнены и уникальны.",
                nameof(compounds));
        }

        _store.SetCompounds(compounds);

        await AnalyzeAsync(ct);
    }

    private async Task AnalyzeAsync(CancellationToken ct)
    {
        await _analysis.AnalyzeAsync(ct);

        ErrorMessage = _analysis.ErrorMessage;
    }

    private void SelectPage(PageType page)
    {
        CurrentPage = page switch
        {
            PageType.Servers => ServersPage,
            PageType.Tsn => TsnPage,
            PageType.Monitors => MonitorsPage,
            PageType.Kpu => KpuPage,
            PageType.VideoRecording => VideoRecordingPage,

            _ => throw new ArgumentOutOfRangeException(nameof(page))
        };

        SelectedPage = page;

        this.RaisePropertyChanged(nameof(IsServerPage));
        this.RaisePropertyChanged(nameof(IsTsnPage));
        this.RaisePropertyChanged(nameof(IsMonitorPage));
        this.RaisePropertyChanged(nameof(IsKpuPage));
        this.RaisePropertyChanged(nameof(IsVideoRecordingPage));
    }

    private void AddDevice()
    {
        if (SelectedCompound is null)
        {
            ErrorMessage = "Выберите состав";
            return;
        }

        if (string.IsNullOrWhiteSpace(NewDeviceIp))
        {
            ErrorMessage = "Введите IP-адрес";
            return;
        }

        try
        {
            var device = _deviceFactory.Create(NewDeviceType);

            device.Ip = NewDeviceIp.Trim();

            SelectedCompound.Devices.Add(device);

            ErrorMessage = null;
            IsAddDeviceDialogOpen = false;

            _store.RefreshDevicePages();

            _logger.LogInformation(
                "Добавлено устройство {Type} с IP {Ip}",
                NewDeviceType,
                device.Ip);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;

            _logger.LogError(
                ex,
                "Ошибка добавления устройства");
        }
    }
}
