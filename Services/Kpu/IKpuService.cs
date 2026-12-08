using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Aliot.Services.Kpu;

public interface IKpuService
{
    Task Beep500Async(string ip, CancellationToken ct = default);
}

public sealed class KpuService : IKpuService
{
    private const int Port = 4001;

    private static readonly byte[] BeepCommand = [0xE8, 0x40, 0x00, 0xD8];
    /*private static readonly byte[] BeepReply = [0xE8, 0x00, 0x18];*/
     
    public async Task Beep500Async(string ip, CancellationToken ct = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        using var tcp = new TcpClient();
        await tcp.ConnectAsync(ip, Port, timeout.Token);

        var stream = tcp.GetStream();
        await stream.WriteAsync(BeepCommand, timeout.Token);

        //пока убрал не знаю как проверять что команда усппещно отправлена надо подумать 
        
        /*var reply = new byte[BeepReply.Length];
        await stream.ReadExactlyAsync(reply, timeout.Token);
        if (!reply.AsSpan().SequenceEqual(BeepReply))
            throw new InvalidOperationException($"неожиданный ответ от кпу {Convert.ToHexString(reply)}");*/
    }
}