<p align="center"><img src="assets/logo.png" width="112" alt="WindowResizer logo"></p>

<h1 align="center">窗口分辨率助手</h1>

<p align="center">从当前可操作的普通应用窗口中选择一个，按窗口外框的物理像素设置宽高，需要时移动到所在屏幕工作区中央；也可以设置全局快捷键，对当时最前台的窗口一键“仅居中”。</p>

## 文档导航

- [当前需求与验收口径](docs/requirements.md)：产品规则、边界，以及“已确认但当前尚未落实”的差距。
- [原始设计（历史记录）](docs/superpowers/specs/2026-12-06-window-resizer-desktop-app-design.md)与[实施计划（历史记录）](docs/superpowers/plans/2026-12-06-window-resizer-ui-and-release.md)：只代表早期版本，不作为当前验收依据。
- [最新发布说明](.github/release-notes.md)：当前发布包含的变化。

本页是使用与构建概览；规则冲突时以当前需求说明为准，当前尚未做到的事项集中列在该文第 7 节。

## 下载与安装

从 [GitHub Releases](https://github.com/lsl1931/window-resizer/releases/latest) 下载最新安装包。

安装包以当前用户身份安装，自身不请求管理员权限。安装后会创建开始菜单快捷方式、标准卸载入口和卸载显示图标；桌面快捷方式默认勾选，可在安装时取消。

> 安装不需要管理员，但运行主程序会请求管理员权限（UAC）；这是为了尝试调整全屏或受保护的游戏窗口，并不保证能越过目标程序自身的保护。当前安装包未进行代码签名，Windows SmartScreen 可能显示“未知发布者”。

## 功能

- **自由分辨率**：输入 `1–10000` 之间的整数宽度和高度。这里的宽高量的是**整个窗口外框的物理像素**（含标题栏和边框），不是窗口内容区，也不是按 DPI 缩放折算的逻辑像素。
- **可选居中**：打开“应用后居中到当前屏幕”开关后，调整尺寸并居中；关闭时保留窗口当前位置。
- **快捷分辨率**：
  - 16:9：1920×1080、1600×900、1280×720
  - 4:3：1920×1440、1600×1200、1280×960
- 点击快捷分辨率只填入输入框，不会立即修改窗口。
- **仅居中**：普通窗口保持当前尺寸，只移动窗口。若目标是最大化或最小化窗口，操作会先把它还原为普通窗口，因此尺寸可能改变；界面应按还原后的实际结果更新（当前差距见需求说明）。也可以双击左侧列表中的窗口，或选中后按 Enter 直接居中。
- **全局快捷键**：在顶栏“快捷键 …”按钮处原地录制，例如按 `Alt+W`。设置后，即使主窗口最小化或收在托盘，按下快捷键就会把**当时最前台的普通应用窗口**（含小对话框）只居中到它所在屏幕工作区的中央，不改宽高；最大化窗口会先还原成普通窗口再居中。成功时不弹提示，失败或前台不是可调整窗口时才用托盘通知说明原因。组合至少包含 `Ctrl` / `Alt` / `Win` 之一加一个普通键；录制中按 `Esc` 取消并恢复旧组合，按钮旁会出现“清除”可随时停用。首次使用**不预设**任何快捷键，顶栏显示“快捷键 未设置”。快捷键被其他程序占用时程序仍可使用，顶栏标明“（未生效）”并给出提示，方便换一个组合。
- **托盘常驻**：点主窗口关闭按钮（X）会收起到系统托盘继续运行，快捷键持续有效；最小化仍进任务栏。托盘图标左键打开主界面，右键菜单有“显示主界面”和“退出”；只有“退出”、系统关机或应用内更新重启才真正结束程序。每个安装首次收起到托盘时会说明一次。再次启动程序只保留一个实例，并把已经打开的主界面（包括藏在托盘里的）叫到前面。
- **记住设置**：正常保存时，关闭软件后再次打开，“应用后居中”会保持上次选择，已设置的快捷键会继续生效；首次使用居中开关默认关闭、快捷键默认未设置。保存失败时会给出提示，不会假装已经记住。
- **超大尺寸提醒**：目标尺寸超过所在屏幕工作区时，会在预览和状态中给出提醒，不会阻止执行；更完整的最终矩形越界规则见需求说明。
- **目标预览**：右侧在选窗、改宽高、切换快捷项或开关、刷新列表时更新屏幕工作区、当前窗口和目标窗口预览；开启居中时显示参考线，目标尺寸超过工作区时给出预览提醒。预览不会后台持续跟踪被其他程序移动或缩放的窗口，外部变化后请先刷新。
- **一键更新**：点击顶栏“检查更新”联网比对 GitHub Releases；已是最新时在状态栏提示，发现新版本时弹窗提示（更新说明仅在确实取得时按原文显示，详见需求说明）。点击“立即更新”后自动下载安装包，核对文件与发布元数据中的 SHA-256 一致后，启动安装并重启新版，全程无需打开浏览器；下载或校验失败时可重试。SHA-256 校验用于发现下载损坏或不匹配，**不等于代码签名或发布者身份认证**。
- **更新检查兜底**：GitHub 接口限流、拒绝访问或服务端错误时，自动改用官方发布网页获取版本、安装包地址和 SHA-256 指纹，不会直接把限流误报成断网。
- 刷新窗口列表时，若之前选择的窗口仍在可操作列表中，会保留该选择。

![窗口分辨率助手界面](docs/design/window-resizer-implemented.png)

## 系统要求

- Windows 10（1903 及以上）/ Windows 11，x64
- .NET Framework 4.8（Windows 10 1903 及以上和 Windows 11 默认自带；更早的 Windows 10 不在支持范围）

## 本地构建

运行自动化测试并构建程序：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build.ps1
```

输出：`dist\WindowResizer.exe`

生成安装包需要 Inno Setup 6：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build-installer.ps1
```

输出：`dist\installer\`（安装包文件名中的版本号来自 `version.txt`）

## 项目结构

- `docs/requirements.md`：当前有效的需求、验收口径和已确认但尚未落实的差距。
- `docs/superpowers/`：原始设计与实施计划，仅作为历史记录。
- `version.txt`：版本号的唯一来源；构建、安装包和发布流程都从这里读取。
- `src/WindowResizer.cs`：WinForms 界面与操作流程。
- `src/Presentation/Controls/`：目标窗口预览等界面组件。
- `src/Host/`：程序启动和对象组装，只在这里连接具体实现。
- `src/Application/`：窗口调整与自动更新的业务入口，以及所需能力的约定。
- `src/Domain/`：尺寸、版本比较、安装包来源与摘要等纯规则。
- `src/Platform/`：Windows 窗口、全局快捷键与单实例、图标、GitHub、下载、哈希和 PowerShell 安装适配。
- `src/WindowResizer.manifest`：声明管理员权限，用于操作全屏游戏窗口。
- `tests/GeometryTests.cs`：界面、更新解析、安装脚本和控件回归测试。
- `tests/DomainRulesTests.cs`：不依赖 WinForms 的纯规则测试。
- `tests/WindowApplicationTests.cs`：使用假窗口系统的窗口业务测试。
- `tests/UpdateApplicationTests.cs`：使用假下载和假安装器的更新业务测试。
- `assets/logo.svg`：Logo 矢量源文件。
- `assets/logo.png`：Logo 预览图。
- `assets/icon.ico`：Windows 多尺寸图标。
- `installer/WindowResizer.iss`：Inno Setup 安装器配置。
- `installer/ChineseSimplified.isl`：安装器简体中文语言文件。
- `scripts/build.ps1`：测试并构建主程序。
- `scripts/build-installer.ps1`：构建安装包。
- `scripts/build-icon.ps1`：从 Logo PNG 生成多尺寸 ICO。
- `scripts/check-boundaries.ps1`：限制界面、业务、规则和平台适配之间的依赖方向。
- `.github/workflows/ci.yml`：每次推送和每个合并请求都会构建并运行检查。
- `.github/workflows/release.yml`：标签触发的自动发布流程。
