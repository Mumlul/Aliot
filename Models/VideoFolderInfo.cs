using System.Collections.Generic;

namespace Aliot.Models;

public sealed class VideoFolderInfo
{
    public string DiskPath { get; set; } = string.Empty;

    public List<CameraVideoInfo> Cameras { get; set; } = [];
}