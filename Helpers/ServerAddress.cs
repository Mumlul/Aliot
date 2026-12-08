using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;

namespace Aliot.Helpers;

public static class ServerAddress
{
    public static string? GetPatner(string? ip)
    {
        if (!TryParseIp(ip, out var address))
            return null;

        var bytes = address.GetAddressBytes();
        if (bytes[3] == 255)
            return null;

        bytes[3]++;
        return new System.Net.IPAddress(bytes).ToString();
    }

    public static IReadOnlyList<string> ResolveHosts(string? first, string? second)
    {
        var hosts = new List<string>();

        void Add(string? ip)
        {
            if (TryParseIp(ip, out var address))
            {
                var normalized = address.ToString();
                if(!hosts.Contains(normalized))
                    hosts.Add(normalized);
            }
        }
        
        Add(first);
        Add(second);
        
        foreach (var host in hosts.ToArray())
            Add(GetPatner(host));

        return hosts;
    }

    public static bool TryParseIp(string? ip, out IPAddress address)
    {
        address = IPAddress.None;
        if (string.IsNullOrWhiteSpace(ip))
            return false;

        ip = ip.Trim();

        if (ip.Split('.').Length != 4)
            return false;

        if (!IPAddress.TryParse(ip, out var parsed) ||
            parsed.AddressFamily != AddressFamily.InterNetwork)
            return false;

        address = parsed;
        return true;
    }
}