using System.Collections.Generic;
using Aliot.Models;

namespace Aliot.Services;

public sealed record DeviceProfile (string Login,bool IsWindows);

public static class DeviceProfiles
{
    private static readonly Dictionary<DeviceType, DeviceProfile> Map = new()
    {
        [DeviceType.Server] = new DeviceProfile(AppPaths.ServerLogin, true),
        [DeviceType.Tsn] = new DeviceProfile(AppPaths.TsnLogin, false)
    };

    public static DeviceProfile? Get(DeviceType type) => Map.GetValueOrDefault(type);
}