using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Aliot.Services;

public static class AppPaths
{
    private const string AppName = "";
    private static string Version { get; } = ResolveVersion();
    
    public static string ServerLogin = "Alexx";
    public static string TsnLogin = "root";
    public static string Password = "2663GjkyCdbyGthtDbkr";

    #region Db

        public static string ServerDbLogin = "sa";
        public static string ServerDbName = "video";

    #endregion
    
    //файлы для получения данных 

    #region Server

        public static string VideoAplicationPath = "C:\\VideoServer\\Server\\VideoApplication.exe";
        public static string UpdateContentPath = "C:\\VideoServer\\Update\\ContentUpdate.exe";
        public static string IniPath = "/C:/inetpub/dhcp/dhcpsrv.ini";
        public static string PathToInstalContent = "/S:/Content/InstallResult.json";

    #endregion

    #region Tsn

        public static string TsnBuildVersion = "/opt/VideoService/buildinfo";
        public static string TsnConfigurationPath = "/opt/VideoService/VideoService.dll.config";

    #endregion
    
    
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        AppName);

    public static string ProgramLogFolder { get; } = Path.Combine(Root, "logs");
    
    private static string ResolveVersion()
    {
        var asm = typeof(AppPaths).Assembly;

        var info = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(info))
        {
            var plus = info.IndexOf('+');
            if (plus > 0) info = info[..plus];
            return Sanitize(info);
        }

        return Sanitize(asm.GetName().Version?.ToString() ?? "1.0.0");
    }

    private static string Sanitize(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(value.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
        cleaned = cleaned.Trim().TrimEnd('.', ' ');  
        return string.IsNullOrEmpty(cleaned) ? "unknown" : cleaned;
    }

    
}