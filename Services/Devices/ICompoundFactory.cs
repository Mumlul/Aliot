using System;
using System.Collections.Generic;
using Aliot.Models;

namespace Aliot.Services.Devices;

public interface ICompoundFactory
{
    CompoundEntry Create(
        CompoundType type,
        string? trainNumber,
        string headIp,
        string tailIp);
}

public sealed class CompoundFactory : ICompoundFactory
{
    private readonly IDeviceFactory _deviceFactory;

    public CompoundFactory(IDeviceFactory deviceFactory)
    {
        _deviceFactory = deviceFactory;
    }

    public CompoundEntry Create(
        CompoundType type,
        string? trainNumber,
        string headIp,
        string tailIp)
    {
        var head = (ServerEntry)_deviceFactory.Create(
            DeviceType.Server);

        head.Ip = headIp;
        head.IsHead = true;

        var tail = (ServerEntry)_deviceFactory.Create(
            DeviceType.Server);

        tail.Ip = tailIp;
        tail.IsHead = false;

        var compound = new CompoundEntry
        {
            Type = type,
            TrainNumber = string.IsNullOrWhiteSpace(trainNumber)
                ? "Не прописан"
                : trainNumber.Trim(),
            HeadServer = head,
            TailServer = tail
        };

        compound.Devices.Add(head);
        compound.Devices.Add(tail);

        compound.Devices.Add(CreateKpuEntry(head));
        compound.Devices.Add(CreateKpuEntry(tail));

        return compound;
    }
    
    private KpuEntry CreateKpuEntry(ServerEntry server)
    {
        var kpu = (KpuEntry)_deviceFactory.Create(DeviceType.Kpu);

        var ip = System.Net.IPAddress.Parse(server.Ip);
        var bytes = ip.GetAddressBytes();

        if (bytes.Length != 4 || bytes[3] > 253)
            throw new ArgumentException($"Невозможно вычислить IP КПУ для {server.Ip}");

        bytes[3] += 2;

        kpu.Ip = new System.Net.IPAddress(bytes).ToString();

        return kpu;
    }
}