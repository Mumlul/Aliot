using System.Threading;
using System.Threading.Tasks;
using Aliot.Models;
using Aliot.Services.Ssh;

namespace Aliot.Services.VideoService;

public interface IVideoService
{
    Task<bool> CheckVideoServiceAsync(
        ISshConnectionService ssh,
        CancellationToken ct = default);

    Task<VideoFolderInfo> CheckVideoFolderAsync(
        ISshConnectionService ssh,
        int wagonNumber,
        CancellationToken ct = default);
    
    
}