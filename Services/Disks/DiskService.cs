using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using Aliot.Helpers;
using Aliot.Models;
using Aliot.Services.Ssh;
using Microsoft.Extensions.DependencyInjection;

namespace Aliot.Services.Disks;

public interface IDiskService
{
    bool IsSupported(DeviceType type);

    Task<IReadOnlyList<DiskEntry>> ReadAsync(DeviceType type, ISshConnectionService ssh,
        CancellationToken ct = default);

    Task RefreshAsync(IDeviceEntry device, ISshConnectionService ssh, CancellationToken ct = default);
    
}

public sealed class DiskService : IDiskService
{
    private readonly IServiceProvider _provider;

    public DiskService(IServiceProvider provider) => _provider = provider;

    public bool IsSupported(DeviceType type) =>
        _provider.GetKeyedService<IDiskReader>(type) is not null;

    public async Task<IReadOnlyList<DiskEntry>> ReadAsync(DeviceType type, ISshConnectionService ssh, CancellationToken ct = default)
    {
        var reader = _provider.GetKeyedService<IDiskReader>(type) ??
                     throw new NotSupportedException($"Чтение дисков не предусмотрено");
        return await reader.ReadAsync(ssh, ct);
    }

    public async Task RefreshAsync(IDeviceEntry device, ISshConnectionService ssh, CancellationToken ct = default)
    {
        var disks = await ReadAsync(device.Type, ssh, ct);
        device.Disks.ReplaceWith(disks);
    }
}

