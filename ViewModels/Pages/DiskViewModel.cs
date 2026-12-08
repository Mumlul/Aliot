using System;
using System.Collections.ObjectModel;
using System.Reactive;
using System.Threading.Tasks;
using Aliot.Models;
using Aliot.Services;
using Aliot.Services.Ssh;
using ReactiveUI;

namespace Aliot.ViewModels.Pages;

public sealed class DiskViewModel : ViewModelBase
{
    private readonly ISshConnectionFactory _sshFactory;
    private readonly SshConnectionSettings _connectionSettings;

    public DiskEntry Disk { get; }

    public ObservableCollection<SmartData> SmartDatas { get; } = new();

    public ReactiveCommand<Unit, Unit> CheckSmartCommand { get; }

    public DiskViewModel(
        DiskEntry disk,
        SshConnectionSettings connectionSettings,
        ISshConnectionFactory sshFactory)
    {
        Disk = disk;
        _connectionSettings = connectionSettings;
        _sshFactory = sshFactory;

        CheckSmartCommand =
            ReactiveCommand.CreateFromTask(CheckSmartAsync);
    }

    private async Task CheckSmartAsync()
    {
        await using var ssh = _sshFactory.Create();

        await ssh.ConnectAsync(_connectionSettings);

        var result =
            await RemotePowerShell.ExecuteRemoteCommandListAsync<SmartData>(
                ssh,
                RemotePowerShellCommands.GetSmartData(Disk.Name));

        SmartDatas.Clear();

        foreach (var item in result)
            SmartDatas.Add(item);
    }
}