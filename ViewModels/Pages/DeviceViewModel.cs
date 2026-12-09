using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using Aliot.Models;
using Aliot.Services;
using Aliot.Services.Ssh;

namespace Aliot.ViewModels.Pages;

public sealed class DeviceViewModel : ViewModelBase
{
    private readonly ISshConnectionFactory _sshFactory;

    public IDeviceEntry Device { get; }

    public ServerEntry? Server => Device as ServerEntry;
    public TsnEntry? Tsn => Device as TsnEntry;
    public KpuEntry? Kpu => Device as KpuEntry;
    public SwitchEntry? Switch => Device as SwitchEntry;

    public ObservableCollection<DiskViewModel> DiskViewModels { get; } = [];

    public DeviceViewModel(
        IDeviceEntry device,
        ISshConnectionFactory sshFactory)
    {
        Device = device;
        _sshFactory = sshFactory;

        Device.Disks.CollectionChanged += OnDisksChanged;

        RefreshDiskViewModels();
    }

    private void OnDisksChanged(
        object? sender,
        NotifyCollectionChangedEventArgs e)
    {
        RefreshDiskViewModels();
    }

    private void RefreshDiskViewModels()
    {
        DiskViewModels.Clear();

        // КПУ и другие устройства без SMART не требуют SSH-настроек.
        if (Device.Type is not (DeviceType.Server or DeviceType.Tsn))
            return;

        var login = Device.Type switch
        {
            DeviceType.Server => AppPaths.ServerLogin,
            DeviceType.Tsn => AppPaths.TsnLogin,
            _ => throw new System.NotSupportedException(
                $"SMART не поддерживается для типа {Device.Type}")
        };

        var settings = new SshConnectionSettings(
            Device.Ip,
            22,
            login,
            AppPaths.Password);

        foreach (var disk in Device.Disks.ToList())
        {
            DiskViewModels.Add(
                new DiskViewModel(
                    disk,
                    settings,
                    _sshFactory));
        }
    }
}