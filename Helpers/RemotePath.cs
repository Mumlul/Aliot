using System;
using System.Runtime.InteropServices;

namespace Aliot.Helpers;

public static class RemotePath
{
    public static string Combine(string dir, string name) => dir.TrimEnd('/') + "/" + name;

    public static string Normalize(string? path, bool isWindows)
    {
        path = (path ?? String.Empty).Trim().Replace('\\', '/');
        if (path.Length == 0)
            return "/";

        if (isWindows && path.Length >= 2 && path[1] == ':')
            path = "/" + path;

        if (!path.StartsWith('/'))
            path = "/" + path;

        return FixDriveRoot(path, isWindows);
    }

    public static string? GetParent(string path, bool isWindows)
    {
        if (path == "/")
            return null;

        var trimmed = path.TrimEnd('/');
        var index = trimmed.LastIndexOf('/');
        var parent = index <= 0 ? "/" : trimmed[..index];

        return FixDriveRoot(parent,isWindows);
    }

    private static string FixDriveRoot(string path, bool isWindows) =>
        isWindows && path.Length == 3 && path[2] == ':' ? path + "/" : path;
}