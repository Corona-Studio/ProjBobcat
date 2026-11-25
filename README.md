<p align="center">
  <img src="https://raw.githubusercontent.com/Corona-Studio/ProjBobcat/master/ProjBobcat/ProjBobcat/.nuget/Bobcat.png" alt="ProjBobcat" width="120" height="120" />
</p>

<h1 align="center">ProjBobcat</h1>

<p align="center">
  A modern, NativeAOT-compatible, cross-platform Minecraft launcher core for .NET.
</p>

<p align="center">
  <a href="https://www.nuget.org/packages/ProjBobcat"><img src="https://img.shields.io/nuget/v/ProjBobcat?logo=nuget" alt="NuGet Version" /></a>
  <a href="https://www.nuget.org/packages/ProjBobcat"><img src="https://img.shields.io/nuget/dt/ProjBobcat?logo=nuget" alt="NuGet Downloads" /></a>
  <a href="https://github.com/Corona-Studio/ProjBobcat/actions/workflows/codeql-analysis.yml"><img src="https://github.com/Corona-Studio/ProjBobcat/actions/workflows/codeql-analysis.yml/badge.svg" alt="CodeQL" /></a>
  <a href="https://github.com/Corona-Studio/ProjBobcat/blob/master/LICENSE"><img src="https://img.shields.io/github/license/Corona-Studio/ProjBobcat?label=license" alt="MIT License" /></a>
  <img src="https://img.shields.io/badge/.NET-11.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 11.0" />
  <img src="https://img.shields.io/badge/NativeAOT-Compatible-2EA44F" alt="NativeAOT Compatible" />
</p>

<p align="center">
  <a href="https://corona.studio">Website</a>
  · <a href="https://kb.corona.studio/">Knowledge Base</a>
  · <a href="https://www.nuget.org/packages/ProjBobcat">NuGet</a>
  · <a href="https://github.com/Corona-Studio/ProjBobcat/issues">Issues</a>
  · <a href="https://github.com/Corona-Studio/ProjBobcat/blob/master/SECURITY.md">Security</a>
  · <a href="https://github.com/Corona-Studio/ProjBobcat/blob/master/README_zh_cn.md">简体中文</a>
</p>

---

## Overview

ProjBobcat is a next-generation Minecraft launcher core written in C# 15 for `.NET 11`, developed and maintained by Corona Studio and powering [LauncherX](https://github.com/Corona-Studio/LauncherX).

- **NativeAOT & trimming ready** — Built with `IsAotCompatible=true`, source-generated `System.Text.Json` serializer contexts, and an AOT-compatible `SharpJsonRepair` library for fast startup, low memory overhead, and self-contained native binaries.
- **Cross-platform** — Supports Windows (`x64`, `arm64`), macOS (`x64`, `arm64`), and Linux (`x64`, `arm64`), including Windows Bedrock/UWP detection and launching via `DefaultMineCraftUWPCore`.
- **Profile-independent & caller-owned** — Discovers installed versions without creating or mutating legacy launcher profile files, accepts caller-owned `LaunchSettings` and `ILauncherAccountParser` implementations, and uses `IHttpClientFactory` for modern HTTP connection management.

## Capabilities

- **Launch core & version resolution** — `DefaultGameCore`, `DefaultVersionLocator`, and `DefaultLaunchArgumentParser` with recursive version inheritance, version isolation, configurable `NativeReplacementPolicy` (`Disabled`, `LegacyOnly`, `All`), custom JVM/game arguments, environment variables, pre-launch/post-exit/wrapper commands, UTF-8 console encoding, IPv4 networking preference, legacy multiplayer trust-store fixes, and `DefaultMineCraftUWPCore` on Windows.
- **Authentication** — `MicrosoftAuthenticator` (Microsoft OAuth / Xbox Live / XSTS / Minecraft Services with typed `GraphResponse<T>` results), `YggdrasilAuthenticator` (third-party `authlib-injector` servers), `OfflineAuthenticator`, and `ILauncherAccountParser` / `DefaultLauncherAccountParser` (`launcher_accounts.json`).
- **Resource completion & downloading** — `DefaultResourceCompleter` featuring two-phase discovery-then-download, deduplicated stable download totals, SHA-1 verification, segmented multi-part downloads, retries, timeouts, and cancellation; includes `VersionInfoResolver`, `AssetInfoResolver`, `LibraryInfoResolver`, and `GameLoggingInfoResolver` with multi-mirror `DownloadUriInfo` support.
- **Mod loader & modpack installers** — `HighVersionForgeInstaller`, `LegacyForgeInstaller` (`ForgeInstallerFactory`), `FabricInstaller`, `QuiltInstaller`, `OptifineInstaller`, `LiteLoaderInstaller`, `CurseForgeInstaller`, and `ModrinthInstaller` (`.mrpack`).
- **Ecosystem APIs & server ping** — `CurseForgeApiService`, `ModrinthApiService`, and `ServerPingService` (Minecraft Server List Ping with DNS SRV `_minecraft._tcp` lookup and cancellation).
- **Diagnostics & system utilities** — `DefaultGameLogResolver` for structured log4j/stdout parsing, `DefaultLogAnalyzer` for automated crash cause detection (including `UnsupportedClassVersionError` Java mismatches), async cross-platform Java discovery (`SystemInfoHelper.FindJava`), CPU/memory/translation-layer inspection, `TomlParser`, and `SharpJsonRepair`.

## Requirements and Installation

- **Target framework**: `.NET 11` (`net11.0`)
- **Process architecture**: 64-bit (`x64` / `arm64`) recommended; avoid preferring 32-bit builds
- **HTTP client**: Network-backed components accept `IHttpClientFactory` (for example from `Microsoft.Extensions.Http`)

Install from NuGet:

```bash
dotnet add package ProjBobcat
```

Or in the Visual Studio Package Manager Console:

```powershell
Install-Package ProjBobcat
```

You can also add ProjBobcat as a Git submodule and reference `ProjBobcat/ProjBobcat/ProjBobcat.csproj` directly.

## Core Components

| Class | Interface / Base Class | Responsibility |
|:--|:--|:--|
| `DefaultGameCore` | `IGameCore` / `GameCoreBase` | Coordinates version resolution, authentication, argument building, and process launch |
| `DefaultVersionLocator` | `IVersionLocator` / `VersionLocatorBase` | Scans `.minecraft/versions`, resolves version inheritance, and extracts natives/libraries |
| `DefaultLaunchArgumentParser` | `IArgumentParser` / `LaunchArgumentParserBase` | Builds JVM and Minecraft command-line arguments |
| `DefaultResourceCompleter` | `IResourceCompleter` | Resolves, verifies, and downloads missing game jars, assets, libraries, and logging configs |
| `DefaultGameLogResolver` | `IGameLogResolver` | Parses vanilla, Forge/NeoForge, Fabric, Quilt, and legacy log output into structured entries |
| `DefaultLogAnalyzer` | `ILogAnalyzer` | Inspects recent game and crash logs to diagnose common failure causes |
| `ServerPingService` | `ProgressReportBase` | Queries Minecraft server status and latency with optional SRV DNS resolution |

## Quick Start

### 1. Discover Java Runtimes

```csharp
using ProjBobcat.Class.Helper;

var javaPaths = new List<string>();
await foreach (var path in SystemInfoHelper.FindJava(fullSearch: false))
{
    javaPaths.Add(path);
}
```

### 2. Initialize the Core and Scan Versions

```csharp
using ProjBobcat.Class.Model;
using ProjBobcat.DefaultComponent.Launch;
using ProjBobcat.DefaultComponent.Launch.GameCore;
using ProjBobcat.DefaultComponent.Logging;

var rootPath = Path.GetFullPath(".minecraft");
var clientToken = Guid.NewGuid();

using var core = new DefaultGameCore
{
    ClientToken = clientToken,
    RootPath = rootPath,
    VersionLocator = new DefaultVersionLocator(rootPath)
    {
        LauncherAccountParser = new DefaultLauncherAccountParser(rootPath, clientToken)
    },
    GameLogResolver = new DefaultGameLogResolver()
};

var versions = core.VersionLocator.GetAllGames().OfType<VersionInfo>().ToList();
```

### 3. Verify and Complete Game Resources

Resolve a `VersionInfo` for your target `JavaRuntimeInfo`, then run `DefaultResourceCompleter` with the built-in resolvers. Pass custom `DownloadUriInfo` collections to `AssetInfoResolver`, `LibraryInfoResolver`, or `VersionInfoResolver` if you want to use mirror sources.

```csharp
using System.Runtime.InteropServices;
using ProjBobcat.Class.Model;
using ProjBobcat.DefaultComponent;
using ProjBobcat.DefaultComponent.ResourceInfoResolver;

// Obtain IHttpClientFactory from your DI container (e.g. services.AddHttpClient()).
IHttpClientFactory httpClientFactory = ...;

var java = new JavaRuntimeInfo(
    JavaPath: javaPaths[0],
    JavaPlatform: SystemInfoHelper.GetOsPlatform(),
    JavaArch: RuntimeInformation.ProcessArchitecture,
    UseSystemGlfwOnLinux: false,
    UseSystemOpenAlOnLinux: false);

var resolvedGame = core.VersionLocator.ResolveGame(
    versions[0],
    NativeReplacementPolicy.Disabled,
    java)!;

using var completer = new DefaultResourceCompleter
{
    HttpClientFactory = httpClientFactory,
    ResourceInfoResolvers =
    [
        new VersionInfoResolver(),
        new AssetInfoResolver { HttpClientFactory = httpClientFactory },
        new LibraryInfoResolver()
    ]
};

completer.GameResourceInfoResolveStatus += (_, args) =>
    Console.WriteLine($"[Resolve] {args.Status} ({args.Progress.DisplayValue:F1}%)");
completer.DownloadFileChangedEvent += (_, args) =>
    Console.WriteLine($"[Download] {args.ProgressPercentage.DisplayValue:F1}% ({args.Speed:F0} B/s)");
completer.DownloadFileCompletedEvent += (_, args) =>
    Console.WriteLine($"[Completed] Total pending: {args.TotalNeedToDownload}");

var checkResult = await completer.CheckAndDownloadTaskAsync(
    core.RootPath,
    checkLocalFiles: true,
    resolvedGame,
    CancellationToken.None);
```

| Event | Signature | Description |
|:--|:--|:--|
| `GameResourceInfoResolveStatus` | `EventHandler<GameResourceInfoResolveEventArgs>` | Resolver discovery progress and status |
| `DownloadFileChangedEvent` | `EventHandler<DownloadFileChangedEventArgs>` | Aggregate download progress, speed, and byte counts |
| `DownloadFileCompletedEvent` | `EventHandler<GameResourceDownloadedEventArgs>` | Per-file completion notification |

### 4. Configure Authentication

Choose an authenticator backed by your `ILauncherAccountParser` (either `DefaultLauncherAccountParser` or your own implementation):

```csharp
using ProjBobcat.Class.Model.MicrosoftAuth;
using ProjBobcat.DefaultComponent.Authenticator;

var accountParser = core.VersionLocator.LauncherAccountParser!;

// Offline account
var offlineAuth = new OfflineAuthenticator
{
    Username = "Steve",
    LauncherAccountParser = accountParser
};

// Third-party Yggdrasil (authlib-injector) account
var yggdrasilAuth = new YggdrasilAuthenticator
{
    AuthServer = "https://auth.example.com/api/yggdrasil",
    Email = "player@example.com",
    Password = "password",
    HttpClientFactory = httpClientFactory,
    LauncherAccountParser = accountParser
};

// Microsoft account (configure app registration once at startup)
MicrosoftAuthenticator.Configure(new MicrosoftAuthenticatorAPISettings
{
    ClientId = "<your-azure-client-id>",
    TenentId = "consumers",
    Scopes = [MicrosoftAuthenticator.MSAuthScope]
});

var microsoftAuth = new MicrosoftAuthenticator
{
    HttpClientFactory = httpClientFactory,
    LauncherAccountParser = accountParser,
    CacheTokenProvider = async auth =>
    {
        // Load or refresh cached Microsoft Graph OAuth tokens here
        return new CacheTokenProviderResult(false, false, null, null);
    }
};
```

### 5. Launch the Game

```csharp
using ProjBobcat.Class.Model;

var versionId = versions[0].Id;
var launchSettings = new LaunchSettings
{
    GameName = versionId,
    GamePath = core.RootPath,
    GameResourcePath = core.RootPath,
    Version = versionId,
    VersionLocator = core.VersionLocator,
    Authenticator = offlineAuth,
    VersionInsulation = true,
    NativeReplacementPolicy = NativeReplacementPolicy.Disabled,
    UseShellExecute = false,
    GameEnvironmentVariables = [],
    UseV4NetworkingStack = false,
    PreferUtf8Encoding = true,
    AutoApplyFixForOldMultiPlayerGame = false,
    OldGameTrustStorePath = null,
    GameArguments = new GameArguments
    {
        Java = java,
        MinMemory = 512,
        MaxMemory = 2048,
        GcType = GcType.G1Gc,
        Resolution = new ResolutionModel { Width = 1280, Height = 720 }
    }
};

core.LaunchLogEventDelegate += (_, args) =>
    Console.WriteLine($"[Launch] {args.Item} ({args.ItemRunTime.TotalMilliseconds:F0} ms)");
core.GameLogEventDelegate += (_, args) =>
    Console.WriteLine($"[Game] {args.RawContent}");
core.GameExitEventDelegate += (_, args) =>
    Console.WriteLine($"[Exit] Code: {args.ExitCode}");

var launchResult = await core.LaunchTaskAsync(launchSettings);
```

| Event | Signature | Description |
|:--|:--|:--|
| `LaunchLogEventDelegate` | `EventHandler<LaunchLogEventArgs>` | Launcher pipeline stage timings |
| `GameLogEventDelegate` | `EventHandler<GameLogEventArgs>` | Parsed and raw game stdout/stderr log lines |
| `GameExitEventDelegate` | `EventHandler<GameExitEventArgs>` | Game process exit code and exception details |

## Build and Test from Source

```bash
git clone https://github.com/Corona-Studio/ProjBobcat.git
cd ProjBobcat
dotnet restore ProjBobcat/ProjBobcat.slnx
dotnet build ProjBobcat/ProjBobcat.slnx -c Release --no-restore
dotnet test ProjBobcat/ProjBobcat.slnx -c Release --no-build
```

ProjBobcat uses central package management (`Directory.Packages.props`), automatically inheriting the parent policy when embedded as a submodule inside [LauncherX](https://github.com/Corona-Studio/LauncherX) and falling back to standalone package versions otherwise.

## Contributing, Security, and Community

- **Issues & Pull Requests**: Report bugs or contribute improvements via [GitHub Issues](https://github.com/Corona-Studio/ProjBobcat/issues) and [Pull Requests](https://github.com/Corona-Studio/ProjBobcat/pulls).
- **Tutorials & Docs**: Visit the [Corona Studio Knowledge Base](https://kb.corona.studio/).
- **Security**: See [SECURITY.md](https://github.com/Corona-Studio/ProjBobcat/blob/master/SECURITY.md) for supported versions and vulnerability reporting.

## License and Disclaimer

ProjBobcat is licensed under the [MIT License](https://github.com/Corona-Studio/ProjBobcat/blob/master/LICENSE).

ProjBobcat is an independent project and is not affiliated with Mojang Studios or Microsoft. Minecraft is a trademark of Mojang Studios.

<p align="center">
  Copyright © 2026 <a href="https://github.com/Corona-Studio">Corona Studio</a>
</p>
