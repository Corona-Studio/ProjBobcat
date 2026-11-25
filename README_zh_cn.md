<p align="center">
  <img src="https://raw.githubusercontent.com/Corona-Studio/ProjBobcat/master/ProjBobcat/ProjBobcat/.nuget/Bobcat.png" alt="ProjBobcat" width="120" height="120" />
</p>

<h1 align="center">ProjBobcat</h1>

<p align="center">
  基于 .NET 11 构建、全面兼容 NativeAOT 的现代化跨平台 Minecraft 启动核心。
</p>

<p align="center">
  <a href="https://www.nuget.org/packages/ProjBobcat"><img src="https://img.shields.io/nuget/v/ProjBobcat?logo=nuget" alt="NuGet 版本" /></a>
  <a href="https://www.nuget.org/packages/ProjBobcat"><img src="https://img.shields.io/nuget/dt/ProjBobcat?logo=nuget" alt="NuGet 下载量" /></a>
  <a href="https://github.com/Corona-Studio/ProjBobcat/actions/workflows/codeql-analysis.yml"><img src="https://github.com/Corona-Studio/ProjBobcat/actions/workflows/codeql-analysis.yml/badge.svg" alt="CodeQL" /></a>
  <a href="https://github.com/Corona-Studio/ProjBobcat/blob/master/LICENSE"><img src="https://img.shields.io/github/license/Corona-Studio/ProjBobcat?label=license" alt="MIT 许可证" /></a>
  <img src="https://img.shields.io/badge/.NET-11.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 11.0" />
  <img src="https://img.shields.io/badge/NativeAOT-Compatible-2EA44F" alt="兼容 NativeAOT" />
</p>

<p align="center">
  <a href="https://corona.studio">官方网站</a>
  · <a href="https://kb.corona.studio/">CSKB 教程库</a>
  · <a href="https://www.nuget.org/packages/ProjBobcat">NuGet</a>
  · <a href="https://github.com/Corona-Studio/ProjBobcat/issues">问题反馈</a>
  · <a href="https://github.com/Corona-Studio/ProjBobcat/blob/master/SECURITY.md">安全策略</a>
  · <a href="https://github.com/Corona-Studio/ProjBobcat/blob/master/README.md">English</a>
</p>

---

## 项目简介

ProjBobcat 是由日冕工作室（Corona Studio）研发并维护的下一代 Minecraft 启动核心，使用 C# 15 与 `.NET 11` 编写，也是 [LauncherX](https://github.com/Corona-Studio/LauncherX) 的底层启动与资源引擎。

- **全面支持 NativeAOT 与裁剪** — 启用 `IsAotCompatible=true`，使用源代码生成的 `System.Text.Json` 序列化上下文以及 AOT 兼容的 `SharpJsonRepair`，实现极快的启动速度、更低的内存占用，并可编译为自包含原生二进制文件。
- **全平台支持** — 原生支持 Windows（`x64`、`arm64`）、macOS（`x64`、`arm64`）与 Linux（`x64`、`arm64`），并在 Windows 上提供基岩版 / UWP 版本的检测与启动（`DefaultMineCraftUWPCore`）。
- **配置解耦、由调用方主导** — 版本扫描不会创建或改写旧版启动器配置；启动参数完全由调用方传入 `LaunchSettings` 与 `ILauncherAccountParser` 控制，并通过 `IHttpClientFactory` 管理现代 HTTP 连接池。

## 核心能力

- **启动核心与版本解析** — `DefaultGameCore`、`DefaultVersionLocator` 与 `DefaultLaunchArgumentParser`，支持递归版本继承、版本隔离、可配置的 `NativeReplacementPolicy`（`Disabled`、`LegacyOnly`、`All`）、自定义 JVM/游戏参数、环境变量、启动前/退出后/包装命令、UTF-8 编码偏好、IPv4 网络栈偏好、旧版多人游戏信任库修复以及 Windows UWP 启动。
- **身份验证体系** — 支持 `MicrosoftAuthenticator`（微软 OAuth / Xbox Live / XSTS / Minecraft Services，返回强类型 `GraphResponse<T>`）、`YggdrasilAuthenticator`（第三方 `authlib-injector` 外置登录）、`OfflineAuthenticator`（离线验证）以及可扩展的 `ILauncherAccountParser` / `DefaultLauncherAccountParser`（`launcher_accounts.json`）。
- **资源补全与多线程下载** — `DefaultResourceCompleter` 采用“先解析后下载”的两阶段流程，提供去重后的稳定下载总数、SHA-1 校验、分段并发下载、重试、超时与取消支持；内置 `VersionInfoResolver`、`AssetInfoResolver`、`LibraryInfoResolver` 与 `GameLoggingInfoResolver`，并支持通过 `DownloadUriInfo` 配置多镜像源。
- **模组加载器与整合包安装** — 内置 `HighVersionForgeInstaller`、`LegacyForgeInstaller`（`ForgeInstallerFactory`）、`FabricInstaller`、`QuiltInstaller`、`OptifineInstaller`、`LiteLoaderInstaller`、`CurseForgeInstaller` 与 `ModrinthInstaller`（`.mrpack`）。
- **生态 API 与服务器状态检测** — 提供 `CurseForgeApiService`、`ModrinthApiService` 与 `ServerPingService`（Minecraft Server List Ping，支持 `_minecraft._tcp` DNS SRV 解析与取消令牌）。
- **日志诊断与系统工具** — `DefaultGameLogResolver` 支持结构化解析原版与主流模组加载器日志；`DefaultLogAnalyzer` 可自动分析常见崩溃原因（包括 `UnsupportedClassVersionError` Java 版本不匹配）；同时提供跨平台异步 Java 检索（`SystemInfoHelper.FindJava`）、CPU/内存/转译层检测、`TomlParser` 与 `SharpJsonRepair`。

## 环境要求与安装

- **目标框架**：`.NET 11`（`net11.0`）
- **运行架构**：推荐使用 64 位（`x64` / `arm64`），请勿勾选优先 32 位生成
- **HTTP 客户端**：需要联网的组件使用标准 `IHttpClientFactory`（例如 `Microsoft.Extensions.Http`）

通过 .NET CLI 安装 NuGet 包：

```bash
dotnet add package ProjBobcat
```

或在 Visual Studio 包管理器控制台中执行：

```powershell
Install-Package ProjBobcat
```

也可以将本仓库作为 Git 子模块引入，并直接引用 `ProjBobcat/ProjBobcat/ProjBobcat.csproj`。

## 核心组件

| 类 | 接口 / 基类 | 职责 |
|:--|:--|:--|
| `DefaultGameCore` | `IGameCore` / `GameCoreBase` | 协调整体启动流程、凭据验证、参数生成与进程托管 |
| `DefaultVersionLocator` | `IVersionLocator` / `VersionLocatorBase` | 扫描 `.minecraft/versions`、解析版本继承关系并提取 Native 与库文件 |
| `DefaultLaunchArgumentParser` | `IArgumentParser` / `LaunchArgumentParserBase` | 生成 JVM 与 Minecraft 启动命令行参数 |
| `DefaultResourceCompleter` | `IResourceCompleter` | 校验并下载缺失的版本本体、资源文件、依赖库与日志配置 |
| `DefaultGameLogResolver` | `IGameLogResolver` | 将原版、Forge/NeoForge、Fabric、Quilt 与旧版日志解析为结构化条目 |
| `DefaultLogAnalyzer` | `ILogAnalyzer` | 分析近期游戏日志与崩溃报告，定位常见故障原因 |
| `ServerPingService` | `ProgressReportBase` | 查询 Minecraft 服务器状态与延迟，支持 DNS SRV 解析 |

## 快速上手

### 1. 扫描 Java 运行时

```csharp
using ProjBobcat.Class.Helper;

var javaPaths = new List<string>();
await foreach (var path in SystemInfoHelper.FindJava(fullSearch: false))
{
    javaPaths.Add(path);
}
```

### 2. 初始化核心并扫描本地版本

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

### 3. 校验与补全游戏资源

根据目标 `JavaRuntimeInfo` 解析出 `ResolvedGameVersion`，随后配置 `DefaultResourceCompleter`。如需使用第三方镜像源，可向 `AssetInfoResolver`、`LibraryInfoResolver` 或 `VersionInfoResolver` 传入自定义的 `DownloadUriInfo` 列表。

```csharp
using System.Runtime.InteropServices;
using ProjBobcat.Class.Model;
using ProjBobcat.DefaultComponent;
using ProjBobcat.DefaultComponent.ResourceInfoResolver;

// 从依赖注入容器获取 IHttpClientFactory（例如 services.AddHttpClient()）。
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
    Console.WriteLine($"[解析] {args.Status} ({args.Progress.DisplayValue:F1}%)");
completer.DownloadFileChangedEvent += (_, args) =>
    Console.WriteLine($"[下载] {args.ProgressPercentage.DisplayValue:F1}% ({args.Speed:F0} B/s)");
completer.DownloadFileCompletedEvent += (_, args) =>
    Console.WriteLine($"[完成] 待下载总数：{args.TotalNeedToDownload}");

var checkResult = await completer.CheckAndDownloadTaskAsync(
    core.RootPath,
    checkLocalFiles: true,
    resolvedGame,
    CancellationToken.None);
```

| 事件 | 委托签名 | 说明 |
|:--|:--|:--|
| `GameResourceInfoResolveStatus` | `EventHandler<GameResourceInfoResolveEventArgs>` | 资源解析阶段状态与进度 |
| `DownloadFileChangedEvent` | `EventHandler<DownloadFileChangedEventArgs>` | 总体下载进度、速率与字节统计 |
| `DownloadFileCompletedEvent` | `EventHandler<GameResourceDownloadedEventArgs>` | 单个文件下载完成通知 |

### 4. 配置身份验证

使用 `DefaultLauncherAccountParser` 或自定义的 `ILauncherAccountParser` 初始化对应的验证器：

```csharp
using ProjBobcat.Class.Model.MicrosoftAuth;
using ProjBobcat.DefaultComponent.Authenticator;

var accountParser = core.VersionLocator.LauncherAccountParser!;

// 离线验证
var offlineAuth = new OfflineAuthenticator
{
    Username = "Steve",
    LauncherAccountParser = accountParser
};

// 第三方 Yggdrasil（authlib-injector）验证
var yggdrasilAuth = new YggdrasilAuthenticator
{
    AuthServer = "https://auth.example.com/api/yggdrasil",
    Email = "player@example.com",
    Password = "password",
    HttpClientFactory = httpClientFactory,
    LauncherAccountParser = accountParser
};

// 微软正版验证（在应用启动时配置一次应用信息）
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
        // 在此处读取或刷新缓存的 Microsoft Graph OAuth 令牌
        return new CacheTokenProviderResult(false, false, null, null);
    }
};
```

### 5. 启动游戏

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
    Console.WriteLine($"[启动] {args.Item} ({args.ItemRunTime.TotalMilliseconds:F0} ms)");
core.GameLogEventDelegate += (_, args) =>
    Console.WriteLine($"[游戏] {args.RawContent}");
core.GameExitEventDelegate += (_, args) =>
    Console.WriteLine($"[退出] 退出码：{args.ExitCode}");

var launchResult = await core.LaunchTaskAsync(launchSettings);
```

| 事件 | 委托签名 | 说明 |
|:--|:--|:--|
| `LaunchLogEventDelegate` | `EventHandler<LaunchLogEventArgs>` | 启动管线各阶段耗时日志 |
| `GameLogEventDelegate` | `EventHandler<GameLogEventArgs>` | 已解析和原始的游戏标准输出/错误日志 |
| `GameExitEventDelegate` | `EventHandler<GameExitEventArgs>` | 游戏进程退出码与异常信息 |

## 从源码构建与测试

```bash
git clone https://github.com/Corona-Studio/ProjBobcat.git
cd ProjBobcat
dotnet restore ProjBobcat/ProjBobcat.slnx
dotnet build ProjBobcat/ProjBobcat.slnx -c Release --no-restore
dotnet test ProjBobcat/ProjBobcat.slnx -c Release --no-build
```

ProjBobcat 使用集中包版本管理（`Directory.Packages.props`）：当作为子模块嵌入 [LauncherX](https://github.com/Corona-Studio/LauncherX) 时自动继承宿主版本策略，独立构建时则使用仓库内置的独立版本定义。

## 参与贡献、安全与社区

- **问题反馈与贡献**：欢迎通过 [GitHub Issues](https://github.com/Corona-Studio/ProjBobcat/issues) 与 [Pull Requests](https://github.com/Corona-Studio/ProjBobcat/pulls) 报告问题或提交改进。
- **文档与教程**：访问 [CSKB 日冕知识库](https://kb.corona.studio/) 获取启动器开发指南。
- **安全策略**：有关受支持版本与漏洞反馈流程，请参阅 [SECURITY.md](https://github.com/Corona-Studio/ProjBobcat/blob/master/SECURITY.md)。

## 许可证与免责声明

ProjBobcat 基于 [MIT 许可证](https://github.com/Corona-Studio/ProjBobcat/blob/master/LICENSE)发布。

ProjBobcat 是独立开源项目，与 Mojang Studios 或 Microsoft 不存在隶属或关联关系。Minecraft 是 Mojang Studios 的商标。

<p align="center">
  Copyright © 2026 <a href="https://github.com/Corona-Studio">Corona Studio</a>
</p>
