<p align="center"><img src="assets/logo.png" width="112" alt="WindowResizer logo"></p>

<h1 align="center">窗口分辨率助手</h1>

<p align="center">选择任意窗口，自由设置宽高，需要时移动到屏幕中央。</p>

## 下载与安装

从 [GitHub Releases](https://github.com/lsl1931/window-resizer/releases/latest) 下载最新安装包。

安装包为当前用户安装，不需要管理员权限。安装后会创建桌面和开始菜单快捷方式，并注册标准卸载入口。

> 程序启动时会请求管理员权限（UAC），这是为了调整全屏或受保护的游戏窗口。当前安装包未进行代码签名，Windows SmartScreen 可能显示“未知发布者”。

## 功能

- **自由分辨率**：输入 `1–10000` 之间的整数宽度和高度。
- **可选居中**：打开“应用后居中到当前屏幕”开关后，调整尺寸并居中；关闭时保留窗口当前位置。
- **快捷分辨率**：
  - 16:9：1920×1080、1600×900、1280×720
  - 4:3：1920×1440、1600×1200、1280×960
- 点击快捷分辨率只填入输入框，不会立即修改窗口。
- **仅居中**：保持当前尺寸，只移动窗口；也可以双击左侧列表中的窗口直接居中。
- **记住居中设置**：关闭软件后再次打开，“应用后居中”会保持上次选择；首次使用默认关闭。
- **超大尺寸提醒**：目标尺寸超过当前屏幕工作区时显示提醒，但不会阻止执行。
- **目标预览**：右侧实时显示屏幕工作区、当前窗口和目标窗口；开启居中时显示参考线，超出工作区时给出警示。
- **一键更新**：点击顶栏“检查更新”联网比对 GitHub Releases；已是最新时在状态栏提示，发现新版本时弹窗显示更新说明，点击“立即更新”后自动下载安装包、校验 SHA-256 指纹、静默安装到当前目录并重启新版，全程无需打开浏览器。下载或校验失败时可重试。
- **更新检查兜底**：GitHub 接口限流时自动改用官方发布网页获取版本、安装包地址和 SHA-256 指纹，不会直接把限流误报成断网。
- 刷新窗口列表时保留仍然存在的已选窗口。

![窗口分辨率助手界面](docs/design/window-resizer-implemented.png)

## 系统要求

- Windows 10/11 x64
- .NET Framework 4.8（Windows 10/11 已内置）

## 本地构建

运行程序和几何测试：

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

- `version.txt`：版本号的唯一来源；构建、安装包和发布流程都从这里读取。
- `src/WindowResizer.cs`：WinForms 界面与操作流程。
- `src/Presentation/Controls/`：目标窗口预览等界面组件。
- `src/Host/`：程序启动和对象组装，只在这里连接具体实现。
- `src/Application/`：窗口调整与自动更新的业务入口，以及所需能力的约定。
- `src/Domain/`：尺寸、版本比较、安装包来源与摘要等纯规则。
- `src/Platform/`：Windows 窗口、图标、GitHub、下载、哈希和 PowerShell 安装适配。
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
- `.github/workflows/ci.yml`：每次提交和合并前构建并运行检查。
- `.github/workflows/release.yml`：标签触发的自动发布流程。
