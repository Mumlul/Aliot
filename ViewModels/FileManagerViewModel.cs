using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive;
using System.Threading.Tasks;
using Aliot.Helpers;
using Aliot.Models;
using Aliot.Services;
using Aliot.Services.Ssh;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;

namespace Aliot.ViewModels;


public class FileManagerViewModel : ViewModelBase
{
     private const long MaxPreviewBytes = 1024 * 1024;

    private readonly IDeviceEntry _device;
    private readonly DeviceProfile _profile;
    private readonly ISshConnectionFactory _sshFactory;
    private ISshConnectionService? _ssh;

    public FileManagerViewModel(IDeviceEntry device, ISshConnectionFactory sshFactory)
    {
        _device = device;
        _sshFactory = sshFactory;
        _profile = DeviceProfiles.Get(device.Type)
                   ?? throw new NotSupportedException($"Просмотр файлов для {device.Type} не поддерживается");

        Title = $"{device.Name} {device.Ip}";

        var notBusy = this.WhenAnyValue(x => x.IsBusy, busy => !busy);

        OpenCommand = ReactiveCommand.CreateFromTask<RemoteFileItem>(OpenAsync, notBusy);
        UpCommand = ReactiveCommand.CreateFromTask(UpAsync, notBusy);
        RefreshCommand = ReactiveCommand.CreateFromTask(() => LoadAsync(CurrentPath), notBusy);
        GoCommand = ReactiveCommand.CreateFromTask(
            () => LoadAsync(RemotePath.Normalize(PathInput, _profile.IsWindows)), notBusy);

        foreach (var command in new IHandleObservableErrors[] { OpenCommand, UpCommand, RefreshCommand, GoCommand })
            command.ThrownExceptions.Subscribe(ex => ErrorMessage = ex.Message);

        RefreshCommand.Execute().Subscribe();
    }

    public string Title { get; }
    public ObservableCollection<RemoteFileItem> Items { get; } = [];

    [Reactive] public string CurrentPath { get; private set; } = "/";
    [Reactive] public string PathInput { get; set; } = "/";
    [Reactive] public RemoteFileItem? SelectedItem { get; set; }
    [Reactive] public string? FileContent { get; private set; }
    [Reactive] public string? ErrorMessage { get; private set; }
    [Reactive] public bool IsBusy { get; private set; }

    public ReactiveCommand<RemoteFileItem, Unit> OpenCommand { get; }
    public ReactiveCommand<Unit, Unit> UpCommand { get; }
    public ReactiveCommand<Unit, Unit> RefreshCommand { get; }
    public ReactiveCommand<Unit, Unit> GoCommand { get; }

    private async Task LoadAsync(string path)
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            IReadOnlyList<RemoteFileItem> items =
                _profile.IsWindows && path == "/"
                    ? GetWindowsDrives()
                    : await (await GetSshAsync()).ListDirectoryAsync(path);

            Items.ReplaceWith(items
                .OrderByDescending(i => i.IsDirectory)
                .ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase));

            CurrentPath = path;
            PathInput = path;
            FileContent = null;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task UpAsync()
    {
        var parent = RemotePath.GetParent(CurrentPath, _profile.IsWindows);
        if (parent is not null)
            await LoadAsync(parent);
    }

    private async Task OpenAsync(RemoteFileItem item)
    {
        if (item.IsDirectory)
        {
            await LoadAsync(item.FullPath);
            return;
        }

        if (item.IsLink)
        {
            try
            {
                await LoadAsync(item.FullPath);
                return;
            }
            catch
            {
            }
        }

        await ShowFileAsync(item);
    }

    private async Task ShowFileAsync(RemoteFileItem item)
    {
        if (item.Size > MaxPreviewBytes)
        {


FileContent = $"Файл слишком большой для просмотра ({item.Size / 1024 / 1024} МБ)";
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            FileContent = await (await GetSshAsync()).ReadFileAsync(item.FullPath);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private IReadOnlyList<RemoteFileItem> GetWindowsDrives()
    {
        var names = _device.Disks.Select(d => d.Name).Where(n => !string.IsNullOrEmpty(n)).ToList();
        if (names.Count == 0)
            names.Add("C:");

        return names
            .Select(n => new RemoteFileItem(n, RemotePath.Normalize(n, isWindows: true),
                IsDirectory: true, IsLink: false, Size: 0, LastModified: default))
            .ToList();
    }

    private async Task<ISshConnectionService> GetSshAsync()
    {
        if (_ssh is { IsConnected: true })
            return _ssh;

        if (_ssh is not null)
            await _ssh.DisposeAsync();

        _ssh = _sshFactory.Create();
        await _ssh.ConnectAsync(new SshConnectionSettings(_device.Ip, 22, _profile.Login, AppPaths.Password));
        return _ssh;
    }

    public async ValueTask DisposeAsync()
    {
        if (_ssh is not null)
            await _ssh.DisposeAsync();
        _ssh = null;
    }
}