using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Aliot.Models;
using Aliot.Services.Ssh;

namespace Aliot.Services.Network;

public interface IAdapterReader
{
    Task<IReadOnlyList<EthernetAdapter>> ReadAsync(ISshConnectionService ssh, CancellationToken ct = default);
}

public class WindowsAdapterReader : IAdapterReader
{
    private const string Script = """
                                  $ipv4 = '^\d{1,3}(\.\d{1,3}){3}$'

                                  $res = foreach ($c in Get-CimInstance Win32_NetworkAdapterConfiguration -Filter 'IPEnabled=True') {
                                      $a = Get-CimInstance Win32_NetworkAdapter -Filter "Index=$($c.Index)"
                                      $ips = @($c.IPAddress)
                                      $masks = @($c.IPSubnet)
                                  
                                      $i = 0..($ips.Count - 1) |
                                          Where-Object { $ips[$_] -match $ipv4 } |
                                          Select-Object -First 1
                                  
                                      [pscustomobject]@{
                                          Name        = $a.NetConnectionID
                                          Description = $c.Description
                                          Ip          = if ($null -ne $i) { $ips[$i] } else { $null }
                                          Mask        = if ($null -ne $i) { $masks[$i] } else { $null }
                                          Dhcp        = [bool]$c.DHCPEnabled
                                          Mac         = $c.MACAddress
                                      }
                                  }

                                  $res
                                  """;
        

    private sealed record Raw(string? Name, string? Description, string? Ip, string? Mask, bool Dhcp, string? Mac);
    
    public async Task<IReadOnlyList<EthernetAdapter>> ReadAsync(ISshConnectionService ssh, CancellationToken ct = default)
    {
        var raw = await RemotePowerShell.RunJsonAsync<Raw>(ssh, Script, ct);

        return raw.Select(r => new EthernetAdapter
        {
            Name = r.Name ?? string.Empty,
            Description = r.Description ?? string.Empty,
            AddressIpv4 = r.Ip ?? string.Empty,
            DhcpEnable = r.Dhcp.ToString(),
            Mac = r.Mac ?? string.Empty,
            Mask = r.Mask ?? string.Empty
        }).ToList();
    }
}