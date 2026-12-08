using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Aliot.Models;

namespace Aliot.Services.Ssh;

public interface ISshConnectionService : IAsyncDisposable
{
    bool IsConnected { get; }
    event EventHandler<bool>? ConnectionStateChanged;
    Task ConnectAsync(SshConnectionSettings settings,CancellationToken ct=default);
    Task DisconnectAsync();

    Task<SshCommadResult> ExecuteASync(string command, TimeSpan? timeout=null,CancellationToken ct=default);

    Task<string> ReadFileAsync(string remotePath, CancellationToken ct = default);
    Task DownloadFileASync(string remotePath, Stream destination, CancellationToken ct = default);
    Task<IReadOnlyList<RemoteFileItem>> ListDirectoryAsync(string remotePath, CancellationToken ct = default);
}

public sealed record SshConnectionSettings(
    string Host,
    int Port,
    string Username,
    string? Password=null,
    string? PrivateKeyPath =null,
    string? PrivateKeyPassphrase=null);

public sealed record SshCommadResult(int ExitCode, string Output, string Error)
{
    public bool IsSuccess => ExitCode == 0;
}