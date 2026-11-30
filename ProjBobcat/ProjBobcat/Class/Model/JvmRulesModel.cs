using System;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using ProjBobcat.Class.Helper;

namespace ProjBobcat.Class.Model;

public class OperatingSystemRules
{
    [JsonPropertyName("name")] public string? Name { get; set; }

    [JsonPropertyName("version")] public string? Version { get; set; }

    [JsonPropertyName("arch")] public string? Arch { get; set; }

    public bool IsAllow() => this.IsAllow(null, null);

    public bool IsAllow(OSPlatform? targetPlatform, Architecture? targetArch)
    {
        var osSymbol = targetPlatform.HasValue
            ? SystemInfoHelper.GetOsSymbol(targetPlatform.Value)
            : Constants.OsSymbol;

        if (!string.IsNullOrEmpty(this.Name) &&
            !this.Name.Equals(osSymbol, StringComparison.OrdinalIgnoreCase)) return false;

        var arch = targetArch ?? RuntimeInformation.OSArchitecture;
        if (!string.IsNullOrEmpty(this.Arch) && !SystemInfoHelper.IsSameArchitecture(this.Arch, arch)) return false;

        if ((targetPlatform == null || targetPlatform == OSPlatform.Windows) && OperatingSystem.IsWindows())
            if (!string.IsNullOrEmpty(this.Version) &&
                this.Version != $"^{Platforms.Windows.SystemInfoHelper.GetWindowsMajorVersion()}\\.")
                return false;

        return true;
    }
}

/// <summary>
///     Jvm规则类
/// </summary>
public class JvmRules
{
    /// <summary>
    ///     需要执行的操作
    /// </summary>
    [JsonPropertyName("action")]
    public string? Action { get; set; }

    /// <summary>
    ///     使用的操作系统集合
    /// </summary>
    [JsonPropertyName("os")]
    public OperatingSystemRules? OperatingSystem { get; set; }
}