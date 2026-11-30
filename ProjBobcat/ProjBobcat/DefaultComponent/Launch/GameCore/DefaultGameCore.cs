using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.Win32;
using Windows.Win32.Foundation;
using Microsoft.Extensions.Configuration;
using ProjBobcat.Class;
using ProjBobcat.Class.Helper;
using ProjBobcat.Class.Model;
using ProjBobcat.Class.Model.YggdrasilAuth;
using ProjBobcat.DefaultComponent.Authenticator;
using ProjBobcat.Event;

namespace ProjBobcat.DefaultComponent.Launch.GameCore;

/// <summary>
///     表示一个默认的游戏核心。
/// </summary>
public sealed partial class DefaultGameCore : GameCoreBase
{
    /// <summary>
    ///     .minecraft 目录
    /// </summary>
    public override required string RootPath
    {
        get;
        init
        {
            ArgumentException.ThrowIfNullOrEmpty(value);

            field = Path.GetFullPath(value.TrimEnd('/'));
        }
    } = null!;

    [GeneratedRegex(@"\r\n|\r|\n")]
    private static partial Regex CrLfRegex();

    public static void ApplyEnvironmentVariables(ProcessStartInfo process, string[] environmentVariables)
    {
        foreach (var (key, value) in ParseGameEnv(environmentVariables))
            process.EnvironmentVariables[key] = value;
    }

    public static async Task ExtractNativesAsync(
        string rootPath,
        string nativeRootPath,
        IReadOnlyList<NativeFileInfo> natives,
        Architecture? targetArch = null,
        Action<string>? onEntryExtracted = null)
    {
        var effectiveArch = targetArch ?? RuntimeInformation.OSArchitecture;

        if (!Directory.Exists(nativeRootPath))
            Directory.CreateDirectory(nativeRootPath);

        foreach (var n in natives)
        {
            if (string.IsNullOrEmpty(n.FileInfo.Path)) continue;

            var path = Path.Combine(rootPath, GamePathHelper.GetLibraryPath(n.FileInfo.Path));

            if (!File.Exists(path)) continue;

            await using var stream = File.OpenRead(path);
            await using var archive = new ZipArchive(stream, ZipArchiveMode.Read);

            foreach (var entry in archive.Entries)
            {
                var entryName = entry.FullName.Replace('\\', '/');

                if (entry.IsDirectory() || entryName.EndsWith('/'))
                    continue;

                if (ShouldSkipNativeEntry(entryName, n.Extract?.Exclude, effectiveArch))
                    continue;

                var fileName = Path.GetFileName(entryName);
                if (string.IsNullOrEmpty(fileName))
                    continue;

                onEntryExtracted?.Invoke(entry.FullName);

                var extractPath = Path.Combine(nativeRootPath, fileName);

                await using var fs = File.Create(extractPath);
                await using var entryStream = await entry.OpenAsync();

                await entryStream.CopyToAsync(fs);
            }
        }
    }

    private static bool ShouldSkipNativeEntry(string entryName, string[]? exclude, Architecture targetArch)
    {
        if (exclude != null &&
            exclude.Any(e => entryName.StartsWith(e.Replace('\\', '/'), StringComparison.Ordinal)))
            return true;

        if (entryName.StartsWith("META-INF/", StringComparison.OrdinalIgnoreCase))
            return true;

        if (entryName.EndsWith(".sha1", StringComparison.OrdinalIgnoreCase) ||
            entryName.EndsWith(".git", StringComparison.OrdinalIgnoreCase) ||
            entryName.EndsWith(".class", StringComparison.OrdinalIgnoreCase))
            return true;

        // LWJGL 3.3+ native JARs store binaries under <os>/<arch>/<module>/<lib>.
        // Skip entries targeting a different CPU architecture to avoid cross-arch overwrites.
        var firstSlash = entryName.IndexOf('/');
        if (firstSlash > 0)
        {
            var secondSlash = entryName.IndexOf('/', firstSlash + 1);
            if (secondSlash > firstSlash + 1)
            {
                var osSegment = entryName[..firstSlash];
                var archSegment = entryName[(firstSlash + 1)..secondSlash];
                if (IsKnownNativeOsSegment(osSegment) &&
                    SystemInfoHelper.TryParseArch(archSegment, out var entryArch) &&
                    entryArch != targetArch)
                    return true;
            }
        }

        return false;
    }

    private static bool IsKnownNativeOsSegment(string segment) =>
        segment.Equals("linux", StringComparison.OrdinalIgnoreCase) ||
        segment.Equals("windows", StringComparison.OrdinalIgnoreCase) ||
        segment.Equals("macos", StringComparison.OrdinalIgnoreCase) ||
        segment.Equals("osx", StringComparison.OrdinalIgnoreCase) ||
        segment.Equals("freebsd", StringComparison.OrdinalIgnoreCase);

    public static void ApplyWrapperCommand(ProcessStartInfo process, IReadOnlyList<string> wrapper)
    {
        if (wrapper.Count == 0) return;
        ArgumentException.ThrowIfNullOrWhiteSpace(wrapper[0]);
        var prefix = wrapper.Skip(1).Append(process.FileName)
            .Select(DefaultLaunchArgumentParser.QuoteProcessArgument);
        process.Arguments = string.Join(' ', prefix) + " " + process.Arguments;
        process.FileName = wrapper[0];
    }

    private void CleanupOldNatives(LaunchSettings settings)
    {
        var nativeRoot = Path.Combine(this.RootPath, GamePathHelper.GetNativeRoot(settings.Version));
        var di = new DirectoryInfo(nativeRoot);

        if (!di.Exists) return;

        var dirs = di.EnumerateDirectories()
            .Where(d => (DateTime.Now - d.CreationTime).TotalDays >= 1)
            .ToFrozenSet();

        foreach (var dir in dirs)
            try
            {
                DirectoryHelper.CleanDirectory(dir.FullName, true);
            }
            catch (IOException)
            {
                // Ignore
            }
            catch (UnauthorizedAccessException)
            {
                // Ignore
            }
    }

    private static async Task<ProcessStartInfo> StartGameInShellInWindows(
        string rootPath,
        string command,
        bool preferUtf8Encoding)
    {
        var encoding = EncodingHelper.GetUtf8NoBomOrAnsi(preferUtf8Encoding);
        var tempScriptPath = Path.Combine(Path.GetTempPath(), "launch_java_command.bat");
        var fileContent = $"""
                           chcp {encoding.CodePage}
                           @echo off
                           cd /d "{rootPath}"
                           {command}
                           pause
                           """;

        fileContent = CrLfRegex().Replace(fileContent, "\r\n");

        await File.WriteAllTextAsync(tempScriptPath, fileContent, encoding);

        return new ProcessStartInfo("cmd.exe", $"/k \"{tempScriptPath}\"")
        {
            UseShellExecute = true,
            WindowStyle = ProcessWindowStyle.Normal,
            WorkingDirectory = rootPath
        };
    }

    private static async Task<ProcessStartInfo> StartGameInShellInUnix(
        string rootPath,
        string command)
    {
        var tempScriptPath = Path.Combine(Path.GetTempPath(), "launch_java_command.sh");
        await File.WriteAllTextAsync(tempScriptPath, $"""
                                                      #!/bin/bash
                                                      cd "{rootPath}"
                                                      {command}
                                                      exec bash
                                                      """);
        var chmodProcess = Process.Start(new ProcessStartInfo("chmod", $"+x \"{tempScriptPath}\"")
            { UseShellExecute = false });

        ArgumentNullException.ThrowIfNull(chmodProcess);

        await chmodProcess.WaitForExitAsync();

        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            return new ProcessStartInfo("open", $"-a Terminal \"{tempScriptPath}\"")
            {
                UseShellExecute = true
            };

        var terminal = File.Exists("/usr/bin/gnome-terminal") ? "gnome-terminal" : "xterm";
        if (terminal == "gnome-terminal")
            return new ProcessStartInfo(terminal, $"-- bash -c '{tempScriptPath}; exec bash'")
            {
                UseShellExecute = true,
                WorkingDirectory = rootPath
            };

        return new ProcessStartInfo(terminal, $"-e bash -c '{tempScriptPath}; exec bash'")
        {
            UseShellExecute = true,
            WorkingDirectory = rootPath
        };
    }

    private static IReadOnlyDictionary<string, string> ParseGameEnv(string[] lines)
    {
        var result = new Dictionary<string, string>();

        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            var firstEqualIndex = line.IndexOf('=');

            if (firstEqualIndex == -1) continue;

            var key = line[..firstEqualIndex].Trim();
            var value = line[(firstEqualIndex + 1)..];

            if (string.IsNullOrWhiteSpace(key)) continue;

            result[key] = value;
        }

        return result;
    }

    public override async Task<LaunchResult> LaunchTaskAsync(LaunchSettings settings)
    {

        try
        {
            //逐步测量启动时间。
            //Measure the launch time step by step.
            var currentTimestamp = Stopwatch.GetTimestamp();

            #region 解析游戏 Game Info Resolver

            var tempVersion = this.VersionLocator.GetGame(settings.Version);

            if (tempVersion is BrokenVersionInfo brokenVersion)
                return new LaunchResult
                {
                    ErrorType = LaunchErrorType.OperationFailed,
                    Error = new ErrorModel
                    {
                        Error = "Failed to resolve the game.",
                        ErrorMessage = "An error occurred while resolving the game.",
                        Cause = $"[{brokenVersion.BrokenReason}] The game JSON file may be corrupted."
                    }
                };

            var version = (VersionInfo)tempVersion;

            //在以下方法中，我们存储前一个步骤的时间并且重置秒表，以此逐步测量启动时间。
            //In the method InvokeLaunchLogThenStart(args), we storage the time span of the previous process and restart the watch in order that the time used in each step is recorded.
            this.InvokeLaunchLogThenStart(settings.Version, "Resolving game", ref currentTimestamp);

            #endregion

            #region 验证账户凭据 Legal Account Verifier

            this.InvokeLaunchLogThenStart(settings.Version, "Validating account credentials", ref currentTimestamp);

            //以下代码实现了账户模式从离线到在线的切换。
            //The following code switches account mode between offline and yggdrasil.
            var authResult = settings.Authenticator switch
            {
                OfflineAuthenticator off => off.Auth(),
                YggdrasilAuthenticator ygg => await ygg.AuthForProfileTaskAsync(settings.SelectedProfile, true),
                MicrosoftAuthenticator mic => await mic.AuthTaskAsync(),
                _ => null
            };

            this.InvokeLaunchLogThenStart(settings.Version, "Account credential validation completed", ref currentTimestamp);

            //错误处理
            //Error processor
            if (authResult == null || authResult.AuthStatus == AuthStatus.Failed ||
                authResult.AuthStatus == AuthStatus.Unknown)
                return new LaunchResult
                {
                    LaunchSettings = settings,
                    ErrorType = LaunchErrorType.AuthFailed,
                    Error = new ErrorModel
                    {
                        Error = "Authentication failed.",
                        Cause = authResult == null
                            ? "Unknown authenticator."
                            : authResult.AuthStatus switch
                            {
                                AuthStatus.Failed => "The username or password may be incorrect, or the authentication server may be unavailable.",
                                AuthStatus.Unknown => "Unknown error.",
                                _ => "Unknown error."
                            },
                        ErrorMessage = "Failed to validate the credentials."
                    }
                };

            if (authResult.SelectedProfile == null && settings.SelectedProfile == null)
                return new LaunchResult
                {
                    LaunchSettings = settings,
                    ErrorType = LaunchErrorType.OperationFailed,
                    Error = new ErrorModel
                    {
                        Error = "Authentication failed.",
                        Cause = "No profile was selected for launching the game.",
                        ErrorMessage = "No profile was selected."
                    }
                };

            if (settings.SelectedProfile != null && settings.Authenticator is not YggdrasilAuthenticator)
                authResult.SelectedProfile = settings.SelectedProfile;

            #endregion

            #region 解析启动参数 Launch Parameters Resolver

            var java = settings.GameArguments.Java ?? settings.FallBackGameArguments?.Java;
            var isJavaExists = !string.IsNullOrWhiteSpace(java?.JavaPath);

            if (!isJavaExists)
                return new LaunchResult
                {
                    ErrorType = LaunchErrorType.NoJava,
                    Error = new ErrorModel
                    {
                        Cause = "The JRE runtime was not found. The supplied path may be empty or invalid, or the specified file may not exist.",
                        Error = "JRE runtime not found.",
                        ErrorMessage = "The supplied path is empty or invalid, or the specified file does not exist."
                    }
                };

            var argumentParser = new DefaultLaunchArgumentParser(
                this.VersionLocator,
                this.RootPath);

            //以字符串数组形式生成启动参数。
            //Generates launch cmd arguments in string[].
            var resolvedVersion = settings.VersionLocator.ResolveGame(
                (VersionInfo)tempVersion,
                settings.NativeReplacementPolicy,
                java);

            if (resolvedVersion == null)
                return new LaunchResult
                {
                    ErrorType = LaunchErrorType.OperationFailed,
                    Error = new ErrorModel
                    {
                        Error = "Failed to resolve the game.",
                        ErrorMessage = "An error occurred while resolving the game.",
                        Cause = "The game JSON file may be corrupted."
                    }
                };

            var nativeRoot = Path.Combine(this.RootPath, GamePathHelper.CreateNativeRoot(settings.Version));
            var arguments =
                argumentParser.GenerateLaunchArguments(nativeRoot, version, resolvedVersion, settings, authResult);
            this.InvokeLaunchLogThenStart(settings.Version, "Resolving launch arguments", ref currentTimestamp);

            //通过String Builder格式化参数。（转化成字符串）
            //Format the arguments using string builder.(Convert to string)
            // arguments.ForEach(arg => sb.Append(arg.Trim()).Append(' '));
            this.InvokeLaunchLogThenStart(settings.Version, string.Join(Environment.NewLine, arguments),
                ref currentTimestamp);

            #endregion

            #region 解压Natives Natives Decompresser

            try
            {
                var nativeRootPath = Path.Combine(this.RootPath, nativeRoot);

                if (!Directory.Exists(nativeRootPath))
                    Directory.CreateDirectory(nativeRootPath);

                DirectoryHelper.CleanDirectory(nativeRootPath);
                this.CleanupOldNatives(settings);

                await ExtractNativesAsync(
                    this.RootPath,
                    nativeRootPath,
                    resolvedVersion.Natives,
                    java?.JavaArch,
                    entryName => this.InvokeLaunchLogThenStart(settings.Version, $"[Extracting natives] - {entryName}",
                        ref currentTimestamp));
            }
            catch (Exception e)
            {
                return new LaunchResult
                {
                    Error = new ErrorModel
                    {
                        Exception = e
                    },
                    ErrorType = LaunchErrorType.DecompressFailed,
                    LaunchSettings = settings,
                    RunTime = Stopwatch.GetElapsedTime(currentTimestamp)
                };
            }

            #endregion

            #region 启动游戏 Launch

            var rootPath = settings.VersionInsulation
                ? Path.Combine(this.RootPath, GamePathHelper.GetGamePath(settings.Version))
                : this.RootPath;

            ProcessStartInfo psi;

            if (!settings.UseShellExecute)
            {
                var encoding = EncodingHelper.GetUtf8NoBomOrAnsi(settings.PreferUtf8Encoding);

                psi = new ProcessStartInfo(java!.JavaPath, string.Join(' ', arguments))
                {
                    UseShellExecute = false,
                    WorkingDirectory = rootPath,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true,
                    StandardOutputEncoding = encoding,
                    StandardErrorEncoding = encoding
                };
            }
            else
            {
                var normalJavaPath = java!.JavaPath.Replace("javaw", "java", StringComparison.OrdinalIgnoreCase);
                var javaCommand = $"\"{normalJavaPath}\" {string.Join(' ', arguments)}";

                psi = javaCommand switch
                {
                    _ when RuntimeInformation.IsOSPlatform(OSPlatform.Windows) =>
                        await StartGameInShellInWindows(rootPath, javaCommand, settings.PreferUtf8Encoding),
                    _ when RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ||
                           RuntimeInformation.IsOSPlatform(OSPlatform.Linux) =>
                        await StartGameInShellInUnix(rootPath, javaCommand),
                    _ => throw new PlatformNotSupportedException("Unsupported OS platform.")
                };
            }

            if (!settings.UseShellExecute)
            {
                ApplyWrapperCommand(psi, settings.GameWrapperCommand);
                // Patch for third-party launcher
                psi.EnvironmentVariables.Remove("JAVA_TOOL_OPTIONS");

                ApplyEnvironmentVariables(psi, settings.GameEnvironmentVariables);
            }

            #region log4j 缓解措施

            const string log4JKey = "FORMAT_MESSAGES_PATTERN_DISABLE_LOOKUPS";
            const string log4JValue = "true";

            await Task.Run(() =>
            {
                try
                {
                    var configuration = new ConfigurationBuilder()
                        .AddEnvironmentVariables()
                        .Build();

                    if (configuration[log4JKey] == log4JValue) return;

                    Environment.SetEnvironmentVariable(log4JKey, log4JValue,
                        EnvironmentVariableTarget.User);
                }
                catch (Exception e)
                {
                    Console.WriteLine(e);
                }
            });

            this.InvokeLaunchLogThenStart(settings.Version, "Applying log4j mitigation", ref currentTimestamp);

            #endregion

            // arguments.ForEach(psi.ArgumentList.Add);

            var launchWrapper = new LaunchWrapper(authResult, settings)
            {
                GameCore = this,
                Process = Process.Start(psi)
            };

            launchWrapper.Do();
            this.InvokeLaunchLogThenStart(settings.Version, "Launching game", ref currentTimestamp);

            if (launchWrapper.Process == null)
            {
                this.OnGameExit(launchWrapper, new GameExitEventArgs
                {
                    SourceGameId = settings.Version,
                    Exception = null,
                    ExitCode = -1
                });

                return new LaunchResult
                {
                    RunTime = Stopwatch.GetElapsedTime(currentTimestamp),
                    LaunchSettings = settings
                };
            }

            //绑定游戏退出事件。
            //Bind the exit event.
            _ = Task.Run(launchWrapper.Process.WaitForExit)
                .ContinueWith(task =>
                {
                    this.OnGameExit(launchWrapper, new GameExitEventArgs
                    {
                        SourceGameId = settings.Version,
                        Exception = task.Exception,
                        ExitCode = launchWrapper.ExitCode == 0
                            ? ProcessorHelper.TryGetProcessExitCode(launchWrapper.Process, out var code) ? code : 0
                            : launchWrapper.ExitCode
                    });
                });

            if (!string.IsNullOrEmpty(settings.WindowTitle))
                _ = Task.Run(async () =>
                {
                    do
                    {
                        if (launchWrapper.Process == null) break;
                        if (launchWrapper.Process.HasExited) break;

                        if (OperatingSystem.IsWindows() && OperatingSystem.IsWindowsVersionAtLeast(5))
                            _ = PInvoke.SetWindowText(
                                new HWND(launchWrapper.Process.MainWindowHandle),
                                settings.WindowTitle);

                        await Task.Delay(100);
                    } while (string.IsNullOrEmpty(launchWrapper.Process?.MainWindowTitle));
                });

            #endregion

            //返回启动结果。
            //Return the launch result.
            return new LaunchResult
            {
                RunTime = Stopwatch.GetElapsedTime(currentTimestamp),
                GameProcess = launchWrapper.Process,
                LaunchSettings = settings
            };
        }
        catch (Exception ex)
        {
            return new LaunchResult
            {
                LaunchSettings = settings,
                ErrorType = LaunchErrorType.OperationFailed,
                Error = new ErrorModel
                {
                    Exception = ex
                }
            };
        }
    }
}
