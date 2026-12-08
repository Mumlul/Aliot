using System;
using System.Collections.ObjectModel;
using System.Linq;
using Aliot.Models;

namespace Aliot.Services.Devices;

public interface IDeviceRepository
{
    ReadOnlyObservableCollection<IDeviceEntry> Devices { get; }
    bool Add(IDeviceEntry deviceEntry);
    IDeviceEntry? FindByIp(string ip);
    IDeviceEntry? FindByMac(string mac);
}

public sealed class DeviceRepository : IDeviceRepository
{
    private readonly ObservableCollection<IDeviceEntry> _devices = [];

    public DeviceRepository() => Devices = new ReadOnlyObservableCollection<IDeviceEntry>(_devices);
    
    public ReadOnlyObservableCollection<IDeviceEntry> Devices { get; }
    public bool Add(IDeviceEntry device)
    {
        ArgumentNullException.ThrowIfNull(device);

        if (!string.IsNullOrWhiteSpace(device.Mac) && FindByMac(device.Mac) is not null)
            return false;
        _devices.Add(device);
        return true;
    }

    public bool Remove(IDeviceEntry device) => _devices.Remove(device);

    public IDeviceEntry? FindByIp(string ip) =>
        _devices.FirstOrDefault((d => d.Ip == ip.Trim()));

    public IDeviceEntry? FindByMac(string mac) =>
        _devices.FirstOrDefault(d => NormalizedMac(d.Mac) == NormalizedMac(mac));

    private static string NormalizedMac(string Mac) =>
        Mac.Replace(":", "").Replace("-", "").Trim().ToUpperInvariant();
}