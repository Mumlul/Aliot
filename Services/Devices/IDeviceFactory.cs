using System;
using System.Threading.Tasks;
using Aliot.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Aliot.Services.Devices;

public interface IDeviceFactory
{
    IDeviceEntry Create(DeviceType type);
}

public sealed class DeviceFactory : IDeviceFactory
{
    private readonly IServiceProvider _provider;

    public DeviceFactory(IServiceProvider provider) => _provider = provider;

    public IDeviceEntry Create(DeviceType type) =>
        _provider.GetRequiredKeyedService<IDeviceEntry>(type);
}