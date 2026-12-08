using System;
using System.Collections.Generic;
using Aliot.Models;
using Aliot.Services.Parsing;

namespace Aliot.Services.Devices;

public interface IDeviceImporter
{
    IReadOnlyList<IDeviceEntry> Import(string iniContent);
}

public sealed class DeviceImporter : IDeviceImporter
{
    private static readonly IReadOnlyDictionary<string, DeviceType> Groups =
        new Dictionary<string, DeviceType>(StringComparer.OrdinalIgnoreCase)
        {
            ["ТСН"] = DeviceType.Tsn,
            ["Мониторы"] = DeviceType.Monitor,
        };

    private readonly IDeviceFactory _factory;

    public DeviceImporter(IDeviceFactory factory) => _factory = factory;

    public IReadOnlyList<IDeviceEntry> Import(string iniContent)
    {
        var result = new List<IDeviceEntry>();

        foreach (var record in IniParser.Parse(iniContent))
        {
            if (!Groups.TryGetValue(record.Group, out var type))
                continue;

            var device = _factory.Create(type);
            device.Name = record.Group;
            device.Mac = record.Mac;
            device.Ip = record.Ip;
            device.Number = record.Number;

            result.Add(device);
        }

        return result;
    }
}