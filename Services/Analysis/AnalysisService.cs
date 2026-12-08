using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using Aliot.Helpers;
using Aliot.Models;
using Aliot.Services.DB;
using Aliot.Services.Devices;
using Aliot.Services.Disks;
using Aliot.Services.Network;
using Aliot.Services.Ssh;
using Aliot.Services.VideoService;
using Microsoft.Extensions.DependencyInjection;
using Avalonia.Threading;
using Microsoft.Extensions.Logging;

namespace Aliot.Services.Analysis;

public sealed class AnalysisService : IAsyncDisposable
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ISshConnectionFactory _sshFactory;
    private readonly IDeviceImporter _importer;
    private readonly IDiskService _diskService;
    private readonly IAdapterReader _adapterReader;
    private readonly IServerDatabaseService _server;
    private readonly ICompoundStore _store;
    private readonly ILogger<AnalysisService> _logger;
    private readonly Dictionary<string, ISshConnectionService> _connections = new();

    public string? ErrorMessage { get; private set; }

    public AnalysisService(
        ISshConnectionFactory sshFactory,
        IDeviceImporter importer,
        IDiskService diskService,
        IAdapterReader adapterReader,
        IServerDatabaseService databaseService,
        ICompoundStore store,
        ILogger<AnalysisService> logger,
        IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        _sshFactory = sshFactory;
        _importer = importer;
        _diskService = diskService;
        _adapterReader = adapterReader;
        _server = databaseService;
        _store = store;
        _logger = logger;
    }

    public async Task AnalyzeAsync(CancellationToken ct)
    {
        if (_store.Compounds.Count == 0)
            return;

        _logger.LogInformation("Начат анализ устройств");
        ErrorMessage = null;
        var errors = new List<string>();
        var servers = _store.Compounds.SelectMany(c => c.Servers).ToList();

        // Сбрасываем результаты предыдущего анализа дисков.
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            foreach (var server in servers)
            {
                server.IsDiskAnalysisCompleted = false;
                server.VideoDiskPath = string.Empty;
                server.SelectedCamera = null;
                server.Cameras.Clear();
                server.VideoFolderStatus = "Не проверено";
            }

            foreach (var entry in _store.Compounds
                         .SelectMany(c => c.Devices)
                         .Concat(servers)
                         .OfType<DeviceEntryBase>())
                entry.VideoServiceStatus = "Не проверено";

            foreach (var tsn in _store.Compounds.SelectMany(c => c.Tsns))
            {
                tsn.WagonNumber = null;
                tsn.VideoDiskPath = string.Empty;
                tsn.SelectedCamera = null;
                tsn.Cameras.Clear();
                tsn.VideoFolderStatus = "Не проверено";
            }

            foreach (var compound in _store.Compounds)
                compound.UpdateVideoRecordingType();
        });

        await DisconnectAllAsync();

        var results = await Task.WhenAll(servers.Select(s => ConnectAsync(s.Ip, ct)));

        foreach (var (host, ssh, error) in results)
        {
            if (ssh is null)
            {
                _logger.LogWarning(error, "Не удалось подключиться к серверу {Host}", host);
                errors.Add($"{host}: {error?.Message}");
                continue;
            }

            _connections[host] = ssh;
        }

        var serverErrors = await Task.WhenAll(servers
            .Where(s => _connections.ContainsKey(s.Ip))
            .Select(s => ProcessServerAsync(s, _connections[s.Ip], ct)));
        errors.AddRange(serverErrors.SelectMany(e => e));

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            foreach (var compound in _store.Compounds)
            {
                compound.UpdateVideoRecordingType();

                _logger.LogInformation(
                    "Состав {TrainNumber}: тип записи {RecordingType}",
                    compound.TrainNumber,
                    compound.VideoRecordingType);
            }
        });

        // Проверяем серверы только в составах с записью на сервер.
        var recordingServers = _store.Compounds
            .Where(c => c.VideoRecordingType == CompoundVideo.Server)
            .SelectMany(c => c.Servers)
            .Where(s => _connections.ContainsKey(s.Ip))
            .ToList();

        foreach (var server in recordingServers)
        {
            await Try(errors, $"{server.Ip}: проверка VideoApplication",
                () => CheckVideoServiceAsync(new IDeviceEntry[] { server },
                    _connections[server.Ip], ct));
            await Try(errors, $"{server.Ip}: анализ папок видеозаписи",
                () => ProcessServerVideoFolderAsync(server, _connections[server.Ip], ct));
        }

        var compoundErrors = await Task.WhenAll(_store.Compounds
            .Select(compound => ProcessCompoundDevicesAsync(compound, ct)));
        errors.AddRange(compoundErrors.SelectMany(e => e));

        // Номера вагонов нужны до анализа каталогов ТСН.
        foreach (var compound in _store.Compounds)
        {
            await Try(errors, $"Состав {compound.TrainNumber}: таблица tsns",
                () => ProcessTsnWagonNumbersAsync(compound, ct));
        }

        errors.AddRange(await ProcessTsnsAsync(ct));
        _store.RefreshDevicePages();

        if (errors.Count > 0)
        {
            _logger.LogWarning("Анализ завершен с ошибками: {ErrorCount}", errors.Count);
            ErrorMessage = string.Join("\n", errors);
        }
        else
        {
            _logger.LogInformation("Анализ устройств завершен успешно");
        }
    }


    private async Task SetVideoServiceStatusAsync(
        IEnumerable<IDeviceEntry> devices, string status)
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            foreach (var entry in devices.OfType<DeviceEntryBase>())
                entry.VideoServiceStatus = status;
        });
    }

    private async Task CheckVideoServiceAsync(
        IReadOnlyList<IDeviceEntry> devices,
        ISshConnectionService ssh,
        CancellationToken ct)
    {
        if (devices.Count == 0)
            return;

        var device = devices[0];
        await SetVideoServiceStatusAsync(devices, "Проверка...");

        try
        {
            var videoService = _serviceProvider
                .GetRequiredKeyedService<IVideoService>(device.Type);

            var isRunning = await videoService.CheckVideoServiceAsync(ssh, ct);

            await SetVideoServiceStatusAsync(devices, isRunning
                ? "Программа работает"
                : "Программа не запущена");

            _logger.LogInformation(
                "Устройство {Ip}: программа записи запущена — {IsRunning}",
                device.Ip, isRunning);
        }
        catch (OperationCanceledException)
        {
            await SetVideoServiceStatusAsync(devices, "Проверка отменена");
            throw;
        }
        catch
        {
            await SetVideoServiceStatusAsync(devices, "Ошибка проверки");
            throw;
        }
    }

    private static string GetDeviceKey(IDeviceEntry device)
    {
        var identity = !string.IsNullOrWhiteSpace(device.Ip)
            ? device.Ip
            : !string.IsNullOrWhiteSpace(device.Mac)
                ? device.Mac
                : $"{device.Name}:{device.Number}";
        return $"{device.Type}:{identity}";
    }

    private async Task<List<string>> ProcessServerAsync(ServerEntry server, ISshConnectionService ssh, CancellationToken ct)
    {
        var errors = new List<string>();

        var host = server.Ip;

        await Try(errors, $"{host}: диски", async () =>
        {
            var disks = await _diskService.ReadAsync(DeviceType.Server, ssh, ct);

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                server.Disks.ReplaceWith(disks);
                server.IsDiskAnalysisCompleted = true;
            });
        });
        await Try(errors, $"{host}: адаптеры", async () =>
            server.Adapters.ReplaceWith(await _adapterReader.ReadAsync(ssh, ct)));
        
        await Try(errors, $"{host}: версия прошивки", async () =>
        {
            var command = RemotePowerShellCommands.GetExecutableVersion(
                AppPaths.VideoAplicationPath);

            var version = await RemotePowerShell.ExecuteRemoteCommandAsync<RemoteExecutableVersion>(
                ssh, command, ct);

            if (version is null || !version.Exists)
                throw new FileNotFoundException("VideoApplication.exe не найден");

            server.Version = !string.IsNullOrWhiteSpace(version.ProductVersion)
                ? version.ProductVersion
                : version.FileVersion;

            server.ExecutableLastWriteTime =
                DateTimeOffset.Parse(
                        version.LastWriteTime!,
                        CultureInfo.InvariantCulture)
                    .ToLocalTime()
                    .ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

            if (string.IsNullOrWhiteSpace(server.Version))
                throw new InvalidOperationException(
                    "Не указана версия продукта или файла");

            _logger.LogInformation(
                "Сервер {Host}: версия прошивки {Version}",
                host, server.Version);
        });
        
        await Try(errors, $"{host}: версия contentupdate", async () =>
        {
            var command = RemotePowerShellCommands.GetExecutableVersion(
                AppPaths.UpdateContentPath);

            var version = await RemotePowerShell.ExecuteRemoteCommandAsync<RemoteExecutableVersion>(
                ssh, command, ct);

            if (version is null || !version.Exists)
                throw new FileNotFoundException("ContentUpdate.exe не найден");

            server.VersionContentUpdate =
                !string.IsNullOrWhiteSpace(version.ProductVersion)
                    ? version.ProductVersion
                    : version.FileVersion;

            if (string.IsNullOrWhiteSpace(server.VersionContentUpdate))
                throw new InvalidOperationException(
                    "Не указана версия продукта или файла");

            _logger.LogInformation(
                "Сервер {Host}: версия ContentUpdate {Version}",
                host, server.VersionContentUpdate);
        });
        

        await Try(errors, $"{host}:установленный контент", async () =>
        {
            var content = await ssh.ReadFileAsync(AppPaths.PathToInstalContent, ct);

            using var document = JsonDocument.Parse(content);
            var packageName = document.RootElement
                .GetProperty("Package")
                .GetProperty("Name")
                .GetString();

            if (string.IsNullOrWhiteSpace(packageName))
                throw new InvalidOperationException("В JSON не указано имя пакета.");

            _logger.LogInformation(
                "На сервере {Host} установлен контент: {PackageName}",
                host,
                packageName);

            server.InstallContent = packageName;
        });

        await Try(errors, $"{host} подключение к базе данных", async () =>
        {
            var rows = await _server.ReadTableAsync(
                host, "dbo.configuration", ct);

            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
            {
                server.Configurations = rows;
            });
        });
        return errors;
    }

    
    private async Task<List<string>> ProcessCompoundDevicesAsync(
        CompoundEntry compound,
        CancellationToken ct)
    {
        var errors = new List<string>();

        var availableServers = compound.Servers
            .Where(s => _connections.ContainsKey(s.Ip))
            .ToList();

        if (availableServers.Count == 0)
        {
            errors.Add(
                $"Состав {compound.HeadServer.Ip}: нет доступных серверов для чтения устройств");

            return errors;
        }

        foreach (var server in availableServers)
        {
            try
            {
                var ini = await _connections[server.Ip]
                    .ReadFileAsync(AppPaths.IniPath, ct);

                var importedDevices = _importer.Import(ini)
                    .GroupBy(GetDeviceKey, StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
                    .ToList();

                // Не пересоздаём существующие устройства и их ViewModel.
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    var existingKeys = new HashSet<string>(
                        compound.Devices.Select(GetDeviceKey),
                        StringComparer.OrdinalIgnoreCase);

                    foreach (var device in importedDevices)
                    {
                        if (existingKeys.Add(GetDeviceKey(device)))
                            compound.Devices.Add(device);
                    }
                });

                return errors;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(
                    ex,
                    "Не удалось прочитать INI с сервера {Host}",
                    server.Ip);

                if (server == availableServers[^1])
                {
                    errors.Add(
                        $"Состав {compound.HeadServer.Ip}: чтение INI — {ex.Message}");
                }
            }
        }

        return errors;
    }


    private async Task<IEnumerable<string>> ProcessTsnsAsync(CancellationToken ct)
    {
        var tsnByIp = _store.Compounds
            .SelectMany(c => c.Devices)
            .Where(d => d.Type == DeviceType.Tsn && !string.IsNullOrWhiteSpace(d.Ip))
            .GroupBy(d => d.Ip, StringComparer.OrdinalIgnoreCase);

        var recordingTsns = _store.Compounds
            .Where(c => c.VideoRecordingType == CompoundVideo.Tsn)
            .SelectMany(c => c.Tsns)
            .Cast<IDeviceEntry>()
            .ToList();

        var results = await Task.WhenAll(tsnByIp.Select(g =>
            ProcessTsnAsync(g.Key, g.ToList(), recordingTsns
                .Where(t => g.Any(e => ReferenceEquals(e, t)))
                .ToList(), ct)));
        return results.OfType<string>();
    }

    private async Task<string?> ProcessTsnAsync(
        string ip,
        IReadOnlyList<IDeviceEntry> entries,
        IReadOnlyList<IDeviceEntry> recordingEntries,
        CancellationToken ct)
    {
        await using var ssh = _sshFactory.Create();
        try
        {
            
            var errors = new List<string>();
            
            try
            {
                await ssh.ConnectAsync(new SshConnectionSettings(ip, 22, AppPaths.TsnLogin, AppPaths.Password), ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await SetVideoServiceStatusAsync(recordingEntries, "Ошибка подключения");
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    foreach (var tsn in recordingEntries.OfType<TsnEntry>())
                        tsn.VideoFolderStatus = "Ошибка подключения";
                });
                throw;
            }

            await Try(errors, $"{ip}: проверка VideoService",
                () => CheckVideoServiceAsync(recordingEntries, ssh, ct));
            
            await Try(errors, $"{ip}: анализ папок видеозаписи",
                () => ProcessVideoFolderAsync(recordingEntries, ssh, ct));

            var disks = await _diskService.ReadAsync(DeviceType.Tsn, ssh, ct);
            foreach (var entry in entries)
                entry.Disks.ReplaceWith(disks);

            await Try(errors, $"{ip} получение версиии тсн:", async () =>
            {
                var version = await ssh.ReadFileAsync(
                    AppPaths.TsnBuildVersion, ct);

                foreach (var entry in entries)
                    entry.Version = version.Trim();

                _logger.LogInformation(
                    "ТСН {Ip}: версия ПО {Version}",
                    ip, version.Trim());
            });
            
            await Try(errors, $"{ip}: получение конфигурации ТСН", async () =>
            {
                var xml = await ssh.ReadFileAsync(
                    AppPaths.TsnConfigurationPath, ct);

                var document = XDocument.Parse(xml);

                var configs = document
                    .Descendants("appSettings")
                    .Elements("add")
                    .Select(x => new TsnConfigParameter(
                        (string?)x.Attribute("key") ?? "",
                        (string?)x.Attribute("value") ?? ""))
                    .ToList();

                foreach (var entry in entries)
                {
                    if (entry is TsnEntry tsn)
                        tsn.Parameters.ReplaceWith(configs);
                }

                _logger.LogInformation(
                    "ТСН {Ip}: получено параметров конфигурации {Count}",
                    ip, configs.Count);
            });

            return errors.Count > 0 ? string.Join("\n", errors) : null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Ошибка обработки ТСН {Ip}", ip);
            return $"ТСН {ip}: {ex.Message}";
        }
    }
    
    private async Task ProcessServerVideoFolderAsync(
        ServerEntry server, ISshConnectionService ssh, CancellationToken ct)
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
            server.VideoFolderStatus = "Анализ папок...");
        try
        {
            var service = _serviceProvider
                .GetRequiredKeyedService<IVideoService>(DeviceType.Server);
            var result = await service.CheckVideoFolderAsync(ssh, 0, ct);
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                server.VideoDiskPath = result.DiskPath;
                server.Cameras.ReplaceWith(result.Cameras);
                server.SelectedCamera = server.Cameras.FirstOrDefault();
                server.VideoFolderStatus = result.Cameras.Count == 0
                    ? "Папки камер не найдены" : "Анализ завершён";
            });
        }
        catch (OperationCanceledException)
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
                server.VideoFolderStatus = "Анализ отменён");
            throw;
        }
        catch
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
                server.VideoFolderStatus = "Ошибка анализа папок");
            throw;
        }
    }

    private async Task ProcessVideoFolderAsync(
        IReadOnlyList<IDeviceEntry> entries,
        ISshConnectionService ssh,
        CancellationToken ct)
    {
        var tsns = entries.OfType<TsnEntry>().ToList();
        if (tsns.Count == 0)
            return;

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            foreach (var tsn in tsns)
            {
                tsn.VideoDiskPath = string.Empty;
                tsn.SelectedCamera = null;
                tsn.Cameras.Clear();
                tsn.VideoFolderStatus = tsn.WagonNumber is > 0
                    ? "Анализ папок..."
                    : tsn.VideoFolderStatus == "Противоречивые номера вагона"
                        ? tsn.VideoFolderStatus
                        : "Не определён номер вагона";
            }
        });

        var groups = tsns.Where(t => t.WagonNumber is > 0)
            .GroupBy(t => t.WagonNumber!.Value).ToList();
        if (groups.Count == 0)
            return;

        var videoService = _serviceProvider
            .GetRequiredKeyedService<IVideoService>(DeviceType.Tsn);
        var errors = new List<string>();

        foreach (var group in groups)
        {
            try
            {
                var result = await videoService.CheckVideoFolderAsync(ssh, group.Key, ct);

                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    foreach (var tsn in group)
                    {
                        tsn.VideoDiskPath = result.DiskPath;
                        tsn.Cameras.ReplaceWith(result.Cameras);
                        tsn.SelectedCamera = tsn.Cameras.FirstOrDefault();
                        tsn.VideoFolderStatus = "Анализ завершён";
                    }
                });

                _logger.LogInformation(
                    "ТСН {Ip}: вагон {Wagon}, диск {Disk}, камер {Count}",
                    group.First().Ip, group.Key, result.DiskPath, result.Cameras.Count);
            }
            catch (OperationCanceledException)
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    foreach (var tsn in tsns.Where(t => t.VideoFolderStatus == "Анализ папок..."))
                        tsn.VideoFolderStatus = "Анализ отменён";
                });
                throw;
            }
            catch (Exception ex)
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    foreach (var tsn in group)
                        tsn.VideoFolderStatus = "Ошибка анализа папок";
                });
                _logger.LogWarning(ex, "Ошибка анализа папок вагона {Wagon}", group.Key);
                errors.Add($"Вагон {group.Key}: {ex.Message}");
            }
        }

        if (errors.Count > 0)
            throw new InvalidOperationException(string.Join("\n", errors));
    }

    private async Task ProcessTsnWagonNumbersAsync(
        CompoundEntry compound,
        CancellationToken ct)
    {
        var tsns = compound.Tsns.ToList();
        if (tsns.Count == 0)
            return;

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            foreach (var tsn in tsns)
                tsn.WagonNumber = null;
        });

        var wagonNumbers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var conflicts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var errors = new List<string>();
        var readErrors = new List<string>();

        // Читаем таблицу один раз с каждого необходимого сервера состава.
        foreach (var server in compound.Servers)
        {
            try
            {
                var rows = await _server.ReadTableAsync(server.Ip, "dbo.tsns", ct);
                foreach (var row in rows)
                {
                    // ReadTableAsync добавляет поля в порядке столбцов SQL.
                    // Имена столбцов пока неизвестны: 2-й — вагон, 4-й — IP.
                    var values = row.Values.ToArray();
                    if (values.Length < 4)
                        continue;

                    var ip = values[3]?.ToString()?.Trim();
                    if (string.IsNullOrWhiteSpace(ip) ||
                        !int.TryParse(values[1]?.ToString(), NumberStyles.Integer,
                            CultureInfo.InvariantCulture, out var wagonNumber) || wagonNumber <= 0)
                        continue;

                    if (wagonNumbers.TryGetValue(ip, out var previous) && previous != wagonNumber)
                        conflicts.Add(ip);
                    else
                        wagonNumbers[ip] = wagonNumber;
                }

                _logger.LogInformation("Сервер {Ip}: получена таблица tsns", server.Ip);
                // Второй сервер используется как резерв, если первый не дал всех номеров.
                if (tsns.All(t => wagonNumbers.ContainsKey(t.Ip.Trim()) && !conflicts.Contains(t.Ip.Trim())))
                    break;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Не удалось прочитать таблицу tsns с сервера {Ip}", server.Ip);
                readErrors.Add($"{server.Ip}: {ex.Message}");
            }
        }

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            foreach (var tsn in tsns)
            {
                var ip = tsn.Ip.Trim();
                if (!conflicts.Contains(ip) && wagonNumbers.TryGetValue(ip, out var wagonNumber))
                {
                    tsn.WagonNumber = wagonNumber;
                    _logger.LogInformation("ТСН {Ip}: номер вагона {WagonNumber}", ip, wagonNumber);
                }
                else
                {
                    tsn.VideoFolderStatus = conflicts.Contains(ip)
                        ? "Противоречивые номера вагона"
                        : "Не определён номер вагона";
                    errors.Add($"ТСН {ip}: {tsn.VideoFolderStatus} (dbo.tsns)");
                }
            }
        });

        if (errors.Count > 0)
        {
            errors.AddRange(readErrors);
            throw new InvalidOperationException(string.Join("\n", errors));
        }
    }

    private async Task<(string Host, ISshConnectionService? Ssh, Exception? Error)> ConnectAsync(
        string host, CancellationToken ct)
    {
        var ssh = _sshFactory.Create();
        try
        {
            await ssh.ConnectAsync(
                new SshConnectionSettings(host, 22, AppPaths.ServerLogin, AppPaths.Password), ct);
            return (host, ssh, null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Ошибка SSH подключения к {Host}", host);
            await ssh.DisposeAsync();
            return (host, null, ex);
        }
        catch
        {
            await ssh.DisposeAsync();
            throw;
        }
    }

    private async Task Try(List<string> errors, string what, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Ошибка этапа {Stage}", what);
            errors.Add($"{what} — {ex.Message}");
        }
    }

    private async Task DisconnectAllAsync()
    {
        foreach (var ssh in _connections.Values)
            await ssh.DisposeAsync();

        _connections.Clear();
    }

    public async ValueTask DisposeAsync() => await DisconnectAllAsync();
}
