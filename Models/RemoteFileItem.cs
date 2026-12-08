using System;

namespace Aliot.Models;

public sealed record RemoteFileItem(
    string Name,
    string FullPath,
    bool IsDirectory,
    bool IsLink,
    long Size,
    DateTime LastModified
)
{
    public string DisplayName => IsDirectory ? Name + "/" : Name;
}