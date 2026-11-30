using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Extensions.Configuration;
using ProjBobcat.Class.Model;
using FileInfo = System.IO.FileInfo;

namespace ProjBobcat.Class.Helper;

/// <summary>
///     系统信息帮助器。
/// </summary>
public static class SystemInfoHelper
{
    public static OSPlatform GetOsPlatform()
    {
        if (OperatingSystem.IsWindows()) return OSPlatform.Windows;
        if (OperatingSystem.IsMacOS()) return OSPlatform.OSX;
        if (OperatingSystem.IsLinux()) return OSPlatform.Linux;

        throw new PlatformNotSupportedException();
    }

    public static string GetOsSymbol(OSPlatform platform)
    {
        if (platform == OSPlatform.Windows) return Constants.Windows.Os;
        if (platform == OSPlatform.Linux) return Constants.UnixKind.Os;
        if (platform == OSPlatform.OSX) return Constants.MacOs.Os;

        throw new PlatformNotSupportedException($"Unknown operating system: {platform}");
    }

    public static string GetSystemArch() => GetArchName(RuntimeInformation.OSArchitecture);

    public static string GetArchName(Architecture architecture)
    {
        return architecture switch
        {
            Architecture.X86 => "x86",
            Architecture.X64 => "x64",
            Architecture.Arm => "arm32",
            Architecture.Arm64 => "arm64",
            Architecture.LoongArch64 => "loongarch64",
            Architecture.RiscV64 => "riscv64",
            Architecture.Ppc64le => "ppc64le",
            Architecture.S390x => "s390x",
            _ => throw new ArgumentOutOfRangeException(nameof(architecture), architecture, $"Unknown system arch: {architecture}")
        };
    }

    public static bool TryParseArch(string? arch, out Architecture parsed)
    {
        if (string.IsNullOrWhiteSpace(arch))
        {
            parsed = default;
            return false;
        }

        switch (arch.Trim().ToLowerInvariant())
        {
            case "x86" or "i386" or "i686" or "x32":
                parsed = Architecture.X86;
                return true;
            case "x64" or "x86_64" or "amd64":
                parsed = Architecture.X64;
                return true;
            case "arm" or "arm32" or "armhf" or "armv7" or "armv7l":
                parsed = Architecture.Arm;
                return true;
            case "arm64" or "aarch64":
                parsed = Architecture.Arm64;
                return true;
            case "loongarch64":
                parsed = Architecture.LoongArch64;
                return true;
            case "riscv64":
                parsed = Architecture.RiscV64;
                return true;
            case "ppc64le":
                parsed = Architecture.Ppc64le;
                return true;
            case "s390x":
                parsed = Architecture.S390x;
                return true;
            default:
                parsed = default;
                return false;
        }
    }

    public static bool IsSameArchitecture(string? arch, Architecture targetArch)
    {
        if (string.IsNullOrWhiteSpace(arch)) return true;

        return TryParseArch(arch, out var parsed)
            ? parsed == targetArch
            : arch.Trim().Equals(GetArchName(targetArch), StringComparison.OrdinalIgnoreCase);
    }

    [SupportedOSPlatform("windows10.0.10586")]
    [SupportedOSPlatform(nameof(OSPlatform.OSX))]
    public static bool IsRunningUnderTranslation()
    {
        if (OperatingSystem.IsWindows())
            return Platforms.Windows.SystemInfoHelper.IsRunningUnderTranslation();

        if (OperatingSystem.IsMacOS())
            return Platforms.MacOS.SystemInfoHelper.IsRunningUnderTranslation();

        return false;
    }

    public static CPUInfo? GetProcessorUsage()
    {
        if (OperatingSystem.IsWindows())
            return Platforms.Windows.SystemInfoHelper.GetWindowsCpuUsage();

        if (OperatingSystem.IsMacOS())
            return Platforms.MacOS.SystemInfoHelper.GetOSXCpuUsage();

        if (OperatingSystem.IsLinux())
            return Platforms.Linux.SystemInfoHelper.GetLinuxCpuUsage();

        return null;
    }

    public static MemoryInfo? GetMemoryUsage()
    {
        if (OperatingSystem.IsWindows())
            return Platforms.Windows.SystemInfoHelper.GetWindowsMemoryStatus();

        if (OperatingSystem.IsMacOS())
            return Platforms.MacOS.SystemInfoHelper.GetOsxMemoryStatus();

        if (OperatingSystem.IsLinux())
            return Platforms.Linux.SystemInfoHelper.GetLinuxMemoryStatus();

        return null;
    }

    private static bool IsSymbolLink(string path)
    {
        try
        {
            var fileInfo = new FileInfo(path);

            if (!fileInfo.Exists)
                return false;

            return (fileInfo.Attributes & FileAttributes.ReparsePoint) == FileAttributes.ReparsePoint;
        }
        catch (Exception)
        {
            return false;
        }
    }

    [SupportedOSPlatform(nameof(OSPlatform.Windows))]
    [SupportedOSPlatform(nameof(OSPlatform.OSX))]
    [SupportedOSPlatform(nameof(OSPlatform.Linux))]
    public static async IAsyncEnumerable<string> FindJava(bool fullSearch = false)
    {
        var searched = new HashSet<string>();

        if (fullSearch)
            await foreach (var path in DeepJavaSearcher.DeepSearch())
                if (searched.Add(path) && !IsSymbolLink(path))
                    yield return path;

        if (OperatingSystem.IsWindows())
            foreach (var path in Platforms.Windows.SystemInfoHelper.FindJavaWindows())
                if (searched.Add(path) && !IsSymbolLink(path))
                    yield return path;

        if (OperatingSystem.IsMacOS())
            foreach (var path in Platforms.MacOS.SystemInfoHelper.FindJavaMacOS())
                if (searched.Add(path) && !IsSymbolLink(path))
                    yield return path;

        if (OperatingSystem.IsLinux())
            foreach (var path in Platforms.Linux.SystemInfoHelper.FindJavaLinux())
                if (searched.Add(path) && !IsSymbolLink(path))
                    yield return path;

        foreach (var path in FindJavaInOfficialGamePath())
            if (searched.Add(path) && !IsSymbolLink(path))
                yield return path;

        var evJava = FindJavaUsingEnvironmentVariable();

        if (!string.IsNullOrEmpty(evJava) && searched.Add(evJava) && !IsSymbolLink(evJava))
            yield return Path.Combine(evJava, Constants.JavaExecutablePath);
    }

    static IEnumerable<string> FindJavaInOfficialGamePath()
    {
        var basePath = Path.Combine(GamePathHelper.OfficialLauncherGamePath(), "runtime");
        var paths = new[] { "java-runtime-gamma", "java-runtime-alpha", "java-runtime-beta", "jre-legacy" };

        return paths
            .Select(path => Path.Combine(basePath, path, Constants.JavaExecutablePath))
            .Where(File.Exists);
    }

    static string? FindJavaUsingEnvironmentVariable()
    {
        try
        {
            var configuration = new ConfigurationBuilder()
                .AddEnvironmentVariables()
                .Build();
            var javaHome = configuration["JAVA_HOME"];
            return javaHome;
        }
        catch (Exception)
        {
            return null;
        }
    }
}