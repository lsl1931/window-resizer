# WindowResizer

Windows 窗口居中工具。选择一个已打开的窗口后，可以：

- **仅居中**：保留窗口当前尺寸，只移动到所在屏幕的工作区中心。
- **4:3 居中**：按屏幕工作区选择最大的 4:3 尺寸，然后居中。

## 系统要求

Windows 10/11 x64。程序使用系统自带的 .NET Framework 4.8，不包含或安装 Python。

## 开发运行

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build.ps1
.\dist\WindowResizer.exe
```

构建脚本会先运行尺寸计算测试，再生成 `dist\WindowResizer.exe`。构建产物不会提交到 Git。

## 当前体积

- 生产源码：约 10.5 KB，288 行。
- 可执行文件：约 10 KB。
- 当前版本：0.1.0 开发版。

源码和程序无法按字面压缩到原版的 1/1000：原源码只有 14,576 字节，1/1000 约等于 15 字节。当前实现已经改为不携带 Python 运行时的原生桌面方案，并移除了固定 1920x1440 选项和多余界面。