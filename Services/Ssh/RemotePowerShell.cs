
using System;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Aliot.Services.Ssh;

public static class RemotePowerShell
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private const string Prelude = """
        $ProgressPreference = 'SilentlyContinue'
        $ErrorActionPreference = 'Stop'
        try {
            [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false
        } catch {}
        """;

    public static async Task<T[]> RunJsonAsync<T>(
        ISshConnectionService ssh,
        string script,
        CancellationToken ct = default,
        TimeSpan? timeout = null)
    {
        if (string.IsNullOrWhiteSpace(script))
            throw new ArgumentException("Команда не задана", nameof(script));

        var wrappedScript = $$"""
            {{Prelude}}

            try {
                $__result = @(& {
                    {{script}}
                })

                if ($__result.Count -eq 0) {
                    '[]'
                }
                else {
                    ConvertTo-Json -InputObject $__result -Depth 20 -Compress
                }
            }
            catch {
                [Console]::Error.WriteLine($_.ToString())
                exit 1
            }
            """;

        var encoded = Convert.ToBase64String(
            Encoding.Unicode.GetBytes(wrappedScript));

        var result = await ssh.ExecuteASync(
            $"powershell -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encoded}",
            timeout ?? TimeSpan.FromSeconds(60),
            ct);

        var output = result.Output.Trim().TrimStart('\uFEFF');

        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"Ошибка PowerShell. Код: {result.ExitCode}\n" +
                $"Вывод: {Cut(output)}\n" +
                $"Ошибки: {Cut(result.Error)}");
        }

        try
        {
            return JsonSerializer.Deserialize<T[]>(output, Options) ?? [];
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                $"Не удалось разобрать JSON: {ex.Message}\n" +
                $"Вывод: {Cut(output)}");
        }
    }

    public static async Task<T?> ExecuteRemoteCommandAsync<T>(
        ISshConnectionService ssh,
        string command,
        CancellationToken ct = default)
    {
        var result = await RunJsonAsync<T>(ssh, command, ct);

        return result.FirstOrDefault();
    }

    public static Task<T[]> ExecuteRemoteCommandListAsync<T>(
        ISshConnectionService ssh,
        string command,
        CancellationToken ct = default)
    {
        return RunJsonAsync<T>(ssh, command, ct);
    }

    private static string Cut(string? value) =>
        string.IsNullOrEmpty(value)
            ? string.Empty
            : value.Length > 500
                ? value[..500] + "…"
                : value;
}
