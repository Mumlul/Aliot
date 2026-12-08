using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace Aliot.Services.Parsing;

/// <summary>
/// Одна запись из ini: группа из комментария ("; ТСН"), номер ("; 1"), MAC из секции и IPADDR.
/// </summary>
public sealed record IniDeviceRecord(string Group, int? Number, string Mac, string Ip);

/// <summary>
/// Только разбирает текст. Какой это тип устройства — решает DeviceImporter.
/// </summary>
public static class IniParser
{
    private static readonly Regex MacRegex =
        new(@"^[0-9A-Fa-f]{2}([-:][0-9A-Fa-f]{2}){5}$", RegexOptions.Compiled);

    private static readonly Regex Spaces = new(@"\s+", RegexOptions.Compiled);

    public static IReadOnlyList<IniDeviceRecord> Parse(string content)
    {
        var result = new List<IniDeviceRecord>();
        var seen = new HashSet<(string Mac, string Ip)>();

        string? group = null;
        int? number = null;
        string? mac = null;

        using var reader = new StringReader(content);
        string? raw;
        while ((raw = reader.ReadLine()) != null)
        {
            var line = raw.Trim();
            if (line.Length == 0)
                continue;

            // Комментарий: либо номер ("; 1"), либо название группы ("; Мониторы")
            if (line[0] == ';' || line[0] == '#')
            {
                var text = line.TrimStart(';', '#').Trim();
                if (text.Length == 0)
                    continue;

                if (int.TryParse(text, out var n))
                {
                    number = n;
                }
                else
                {
                    group = Spaces.Replace(text, " ");
                    number = null;
                }

                mac = null;
                continue;
            }

            if (line[0] == '[' && line[^1] == ']')
            {
                var name = line[1..^1].Trim();
                if (MacRegex.IsMatch(name))
                {
                    mac = name.Replace(':', '-').ToUpperInvariant();
                }
                else
                {
                    mac = null;
                    group = null;
                    number = null;
                }

                continue;
            }

            if (mac is null || group is null)
                continue;

            var eq = line.IndexOf('=');
            if (eq <= 0)
                continue;

            if (!line[..eq].Trim().Equals("IPADDR", StringComparison.OrdinalIgnoreCase))
                continue;

            var ip = line[(eq + 1)..].Trim();
            if (ip.Length == 0)
                continue;

            if (seen.Add((mac, ip)))
                result.Add(new IniDeviceRecord(group, number, mac, ip));
        }

        return result;
    }
}
