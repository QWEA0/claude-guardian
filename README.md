<div align="center">
  <img src="Assets/icon_256.png" width="120" alt="Claude Guardian" />
  <h1>Claude Guardian</h1>
  <p>Windows 桌面小工具：监控并一键清理 <code>claude.exe</code> / <code>codex.exe</code> 遗留的僵尸进程</p>
</div>

---

## 为什么需要它

Claude Code / Codex 的 VSCode 插件在后台升级、或者标签页没有正常关闭时，会留下大量常驻子进程 —— 它们不会自动退出，累积几天后能吃掉数 GB 内存。这个工具用来发现并清理它们。

- 实时监控所有 `claude.exe` / `codex.exe` 进程：PID、插件版本、创建时间、内存、CPU 占用
- 自动识别「疑似僵尸」进程（闲置超过 12 小时且 CPU 增量趋近于 0）
- 区分进程来源：VSCode 插件面板拉起的，还是网关/子代理服务常驻调度的（避免误杀正在工作的子代理）
- 分段筛选（全部 / 今日 / 疑似僵尸，仅 Claude / 仅 Codex）
- 多选批量终止，或单条终止
- 系统托盘常驻，双击打开面板，右键菜单一键清理僵尸进程
- 概览卡片：总占用、进程数、vmmem(WSL2) 占用、系统内存进度条

## 界面

暗色毛玻璃卡片、圆角、iOS 风格开关与按压动画，仿 iOS 视觉语言。

## 技术栈

- C# / WPF，`net9.0-windows`
- 直接通过 WMI (`Win32_Process`) 读取进程树，无需管理员权限即可读取同用户下的进程信息
- 自身运行内存占用约 60–150MB，远低于 Electron 方案

## 下载使用

从 [Releases](../../releases) 下载 `ClaudeGuardian-vX.Y.Z-win-x64.zip`，解压后运行 `ClaudeGuardian.exe`。

体积极致轻量（exe 约 600KB），采用 framework-dependent 发布，运行需要机器已安装 **[.NET 9 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/9.0)**（多数装过 Visual Studio / 其他 .NET 应用的 Windows 机器已自带；没有的话双击运行时 Windows 会提示并引导安装）。

## 从源码构建

需要 [.NET 9 SDK](https://dotnet.microsoft.com/download)。

```bash
dotnet build
dotnet run --project ClaudeGuardian.csproj
```

发布单文件可执行程序（framework-dependent，体积最小）：

```bash
dotnet publish -c Release -r win-x64 --self-contained false
```

如果想要不依赖用户机器预装 .NET 的自包含版本（体积会大到 ~170MB）：

```bash
dotnet publish -c Release -r win-x64 --self-contained true
```

## 项目结构

```
ClaudeGuardian/
├── ClaudeGuardian.csproj
├── App.xaml(.cs)              应用入口
├── MainWindow.xaml(.cs)       主窗口 UI + 交互
├── TrayIconHost.cs            系统托盘
├── Models/
│   ├── ProcessInfo.cs         进程数据模型
│   └── RelayCommand.cs        MVVM 命令绑定
├── Services/
│   ├── ProcessScanner.cs      WMI 进程扫描核心
│   └── SystemMemoryService.cs 系统内存 / vmmem 读取
├── ViewModels/
│   └── MainViewModel.cs       主视图模型
├── Converters/
│   └── Converters.cs          XAML 值转换器
├── Styles/
│   └── IosTheme.xaml          iOS 风格主题样式
└── Assets/
    └── app.ico / icon_*.png   应用图标
```

## 判定逻辑

一个进程被标记为「疑似僵尸」需要同时满足：

- 存活时间 ≥ 12 小时
- 最近一次轮询周期内 CPU 增量 < 0.05（基本无活动）

阈值定义在 [`Models/ProcessInfo.cs`](Models/ProcessInfo.cs) 的 `IsStaleCandidate`，可按需调整。

## 贡献

欢迎 PR / Issue。想扩展监控其他 CLI 工具（比如更多 AI Agent 客户端），在 `ProcessScanner.cs` 里加进程名匹配即可。

## License

[MIT](LICENSE)
