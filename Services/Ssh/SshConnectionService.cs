using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Aliot.Models;
using Renci.SshNet;
using Microsoft.Extensions.Logging;

namespace Aliot.Services.Ssh;

public class SshConnectionService : ISshConnectionService
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private SshClient? _sshClient;
    private SftpClient? _sftpClient;
    private readonly ILogger<SshConnectionService> _logger;

    public SshConnectionService(ILogger<SshConnectionService> logger) => _logger = logger;

    public bool IsConnected => _sshClient?.IsConnected==true;
    public event EventHandler<bool>? ConnectionStateChanged;
    
    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync();
        _lock.Dispose();
    }
    
    public async Task ConnectAsync(SshConnectionSettings settings, CancellationToken ct = default)
    {
        _logger.LogInformation("Подключение SSH к {Host}:{Port}", settings.Host, settings.Port);
        await _lock.WaitAsync();

        try
        {
            await DisconnectCoreAsycn();

            var info = CreateConnectionInfo(settings);
            _sshClient = new SshClient(info);
            _sftpClient = new SftpClient(info);

            _sshClient.ErrorOccurred += (_, _) => RaiseState();

            await _sshClient.ConnectAsync(ct);
            await _sftpClient.ConnectAsync(ct);

            RaiseState();
            _logger.LogInformation("SSH подключение к {Host} установлено", settings.Host);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Не удалось установить SSH подключение к {Host}", settings.Host);
            await DisconnectCoreAsycn();
            throw;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task DisconnectAsync()
    {
        await _lock.WaitAsync();
        try
        {
            await DisconnectCoreAsycn();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<SshCommadResult> ExecuteASync(string command, TimeSpan? timeout = null,CancellationToken ct=default)
    {
        var ssh = EnsureConnected(_sshClient);

        using var cmd = ssh.CreateCommand(command);
        if (timeout is not null)
            cmd.CommandTimeout = timeout.Value;
        await cmd.ExecuteAsync(ct);

        _logger.LogDebug("SSH команда завершена с кодом {ExitCode}", cmd.ExitStatus ?? -1);

        return new SshCommadResult(
            cmd.ExitStatus ?? -1,
            cmd.Result ?? string.Empty,
            cmd.Error ?? string.Empty);
    }

    public async Task<string> ReadFileAsync(string remotePath, CancellationToken ct = default)
    {
        _logger.LogDebug("Чтение удаленного файла {RemotePath}", remotePath);
        using var ms = new MemoryStream();
        await DownloadFileASync(remotePath, ms, ct);
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    public Task DownloadFileASync(string remotePath, Stream destination, CancellationToken ct = default)
    {
        var sftp = EnsureConnected(_sftpClient);
        return Task.Run(() => sftp.DownloadFile(remotePath, destination), ct);
    }

    private static ConnectionInfo CreateConnectionInfo(SshConnectionSettings s)
    {
        AuthenticationMethod auth = s.PrivateKeyPath is not null
            ? new PrivateKeyAuthenticationMethod(s.Username, s.PrivateKeyPassphrase is null
                ? new PrivateKeyFile(s.PrivateKeyPath)
                : new PrivateKeyFile(s.PrivateKeyPath, s.PrivateKeyPassphrase))
            : new PasswordAuthenticationMethod(s.Username, s.Password ?? string.Empty);

        return new ConnectionInfo(s.Host, s.Port, s.Username, auth);
    }

    private Task DisconnectCoreAsycn()
    {
        var wasConnected = IsConnected;

        if (_sftpClient is not null)
        {
            if(_sftpClient.IsConnected)
                _sftpClient.Disconnect();
            _sftpClient.Dispose();
            _sftpClient = null;
        }

        if (_sshClient is not null)
        {
            if(_sshClient.IsConnected)
                _sshClient.Disconnect();
            _sshClient.Dispose();
            _sshClient = null;
        }
        
        if(wasConnected)  RaiseState();
        return Task.CompletedTask;
    }
    
    public Task<IReadOnlyList<RemoteFileItem>> ListDirectoryAsync(string remotePath, CancellationToken ct = default)
    {
        _logger.LogDebug("Получение списка файлов {RemotePath}", remotePath);
        var sftp = EnsureConnected(_sftpClient);

        return Task.Run<IReadOnlyList<RemoteFileItem>>(() =>
            sftp.ListDirectory(remotePath)
                .Where(f => f.Name is not "." and not "..")
                .Select(f => new RemoteFileItem(
                    f.Name,
                    f.FullName,
                    f.IsDirectory,
                    f.IsSymbolicLink,
                    f.Length,
                    f.LastWriteTime))
                .ToList(), ct);
    }

    private static T EnsureConnected<T>(T? client) where T : BaseClient =>
        client is { IsConnected: true }
            ? client
            : throw new InvalidOperationException("Ssh е подключен. Сначала Connected");

    private void RaiseState() => ConnectionStateChanged?.Invoke(this, IsConnected);
}
