# WindowResizer UI and Release Implementation Plan

> 历史记录：本文写于早期版本，文中的版本号、步骤和勾选状态只代表当时的实施计划，不得据此判断当前是否完成或通过验收。当前有效需求见[窗口分辨率助手需求说明](../../requirements.md)，版本以仓库根目录的 `version.txt` 为准；README 只负责介绍和上手。

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement the approved free-resolution, optional-centering desktop UI, package it as a Windows installer, and publish version 0.1.0 from a public GitHub repository.

**Architecture:** Keep the single-file WinForms production program and its C# compiler build so there is no runtime packaging dependency. Separate pure geometry decisions into tested methods, then compose the approved two-column UI around those methods. Package the resulting executable with Inno Setup and publish the installer through a GitHub Release.

**Tech Stack:** C# 5, .NET Framework 4.8, WinForms, Windows `csc.exe`, PowerShell, Inno Setup 6, GitHub Actions and GitHub CLI.

**Spec:** `docs/superpowers/specs/2026-12-06-window-resizer-desktop-app-design.md`

## Global Constraints

- Target Windows 10/11 x64.
- Runtime must use .NET Framework 4.8 already included with Windows.
- Width and height must accept integers from 1 through 10000.
- Quick presets fill inputs only; they must not apply immediately.
- Centering must be opt-in and unchecked by default.
- `仅居中` must preserve the target window size.
- Warning only, not blocking, when target size exceeds the current screen work area.
- Version is `0.1.0`.
- Installer is per-user and must not require administrator rights.
- Repository `lsl1931/window-resizer` must finish public.
- Release tag is `v0.1.0`.

---

### Task 1: Extend geometry tests and pure logic

**Files:**
- Modify: `tests/GeometryTests.cs`
- Modify: `src/WindowResizer.cs`

**Interfaces:**
- Consumes: `Rectangle` work area and current window bounds.
- Produces:
  - `Geometry.TargetRect(Rectangle area, Rectangle window, int width, int height, bool center): Rectangle`
  - `Geometry.ExceedsWorkArea(Rectangle area, int width, int height): bool`

- [ ] **Step 1: Add failing tests**

```csharp
private static void ResizeWithoutCenterKeepsPosition()
{
    Rectangle result = Geometry.TargetRect(
        new Rectangle(0, 0, 1920, 1040),
        new Rectangle(100, 120, 800, 600),
        1280, 720, false);
    Equal(100, result.Left);
    Equal(120, result.Top);
    Equal(1280, result.Width);
    Equal(720, result.Height);
}

private static void ResizeWithCenterUsesNewSize()
{
    Rectangle result = Geometry.TargetRect(
        new Rectangle(0, 0, 1920, 1040),
        new Rectangle(100, 120, 800, 600),
        1280, 720, true);
    Equal(320, result.Left);
    Equal(160, result.Top);
    Equal(1280, result.Width);
    Equal(720, result.Height);
}
```

- [ ] **Step 2: Run tests and verify failure**

Run: `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build.ps1`

Expected: compilation fails because `TargetRect` and `ExceedsWorkArea` do not exist.

- [ ] **Step 3: Add skeleton methods that fail predictably**

```csharp
public static Rectangle TargetRect(Rectangle area, Rectangle window,
    int width, int height, bool center)
{
    throw new NotImplementedException("TargetRect");
}

public static bool ExceedsWorkArea(Rectangle area, int width, int height)
{
    throw new NotImplementedException("ExceedsWorkArea");
}
```

- [ ] **Step 4: Implement the methods**

```csharp
public static Rectangle TargetRect(Rectangle area, Rectangle window,
    int width, int height, bool center)
{
    Rectangle sized = new Rectangle(window.Left, window.Top, width, height);
    return center ? CenterIn(area, sized) : sized;
}

public static bool ExceedsWorkArea(Rectangle area, int width, int height)
{
    return width > area.Width || height > area.Height;
}
```

- [ ] **Step 5: Run tests and verify pass**

Run: `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build.ps1`

Expected: all geometry tests print `PASS`, followed by successful compilation.

### Task 2: Replace the compact UI with the approved product layout

**Files:**
- Modify: `src/WindowResizer.cs`

**Interfaces:**
- Consumes: `Geometry.TargetRect`, `Geometry.ExceedsWorkArea`, `Native.EnumerateWindows`, `Native.WorkArea`, `Native.WindowBounds`, `Native.Move`.
- Produces: WinForms controls with accessible names `刷新`, `仅居中`, and the dynamic apply button.

- [ ] **Step 1: Build the two-column shell**

Create a `840 x 640` form with a header, selectable window card on the left, settings card on the right, and a bottom status/action bar. Use a light gray canvas, white cards, blue primary action, and Microsoft YaHei UI fonts.

- [ ] **Step 2: Add selection-driven states**

Disable size inputs, presets, center checkbox, apply button, and center-only button until a window is selected. On selection, fill width and height with the current window size and show the current size pill.

- [ ] **Step 3: Add free inputs and presets**

Create width and height numeric inputs with range 1 through 10000. Add preset chips for `1920x1440`, `1600x1200`, `1280x960`, `1920x1080`, `1600x900`, and `1280x720`. Preset clicks fill both inputs and do not apply.

- [ ] **Step 4: Add optional center behavior**

Centering defaults off. Update helper copy and the apply button label when the checkbox changes. When unchecked, apply a new size at the current window position. When checked, apply the size and center it.

- [ ] **Step 5: Add warning and status feedback**

When the entered size exceeds the selected window's work area, show an amber warning containing the actual work area. Keep apply enabled. Show success or error text in the footer without modal success dialogs.

- [ ] **Step 6: Preserve selection on refresh**

When refreshing, remember the selected window handle, rebuild the list, and restore selection if that handle remains present.

- [ ] **Step 7: Build and verify source behavior**

Run: `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build.ps1`

Expected: tests pass and `dist\WindowResizer.exe` is regenerated.

### Task 3: Add installer packaging

**Files:**
- Create: `installer\WindowResizer.iss`
- Create: `scripts\build-installer.ps1`
- Modify: `scripts\build.ps1`
- Modify: `README.md`

**Interfaces:**
- Consumes: `dist\WindowResizer.exe` and `assets\icon.ico`.
- Produces: `dist\installer\WindowResizer-Setup-0.1.0.exe`.

- [ ] **Step 1: Build a per-user Inno Setup script**

Configure `PrivilegesRequired=lowest`, install to `{localappdata}\Programs\WindowResizer`, create desktop and Start Menu shortcuts, and register the standard uninstaller.

- [ ] **Step 2: Add a one-command installer build script**

The script must call `scripts\build.ps1`, locate `ISCC.exe`, compile `installer\WindowResizer.iss`, and fail if the installer is missing.

- [ ] **Step 3: Embed the application icon and version**

Modify the compiler invocation to include `/win32icon:assets\icon.ico` and `/win32version:0.1.0.0`.

- [ ] **Step 4: Build the installer**

Run: `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build-installer.ps1`

Expected: the setup executable exists in `dist\installer`.

- [ ] **Step 5: Install and uninstall verification**

Run the installer silently, confirm the installed executable launches, confirm the shortcut targets exist, then run the uninstaller and confirm the installed executable is removed.

### Task 4: Add release automation

**Files:**
- Create: `.github\workflows\release.yml`

**Interfaces:**
- Consumes: repository tag `v*` and `scripts\build-installer.ps1`.
- Produces: a GitHub Release containing `WindowResizer-Setup-0.1.0.exe`.

- [ ] **Step 1: Add a Windows release workflow**

Use `actions/checkout@v4`, install Inno Setup with Chocolatey, call the installer build script, and create a Release using the GitHub CLI with `contents: write` permission.

- [ ] **Step 2: Validate workflow syntax**

Parse the YAML with PowerShell ConvertFrom-Yaml if available, or inspect it with `Get-Content`.

### Task 5: Update documentation and publish

**Files:**
- Modify: `README.md`
- Modify: `docs\superpowers\specs\2026-12-06-window-resizer-desktop-app-design.md`

**Interfaces:**
- Consumes: final executable, installer and approved UI.
- Produces: public repository and `v0.1.0` release.

- [ ] **Step 1: Update documentation**

Document free resolution inputs, optional centering, presets, download, install and uninstall behavior.

- [ ] **Step 2: Run final verification**

Run geometry tests, build the installer, run UI automation for:
- resize with center unchecked, verifying left/top unchanged;
- resize with center checked, verifying dimensions and centered position;
- preset click fills inputs without applying;
- only-center preserves dimensions;
- warning appears for oversized input.

- [ ] **Step 3: Commit and push**

Run:
```powershell
git add -- .gitignore README.md assets src tests scripts installer .github docs
git commit -m "feat: add configurable resolution workflow"
git -c "http.https://github.com/.proxy=" push origin main
```

- [ ] **Step 4: Make repository public**

Run:
```powershell
gh repo edit lsl1931/window-resizer --visibility public --accept-visibility-change-consequences
```

- [ ] **Step 5: Tag and release**

Run:
```powershell
git tag v0.1.0
git -c "http.https://github.com/.proxy=" push origin v0.1.0
gh release create v0.1.0 "dist\installer\WindowResizer-Setup-0.1.0.exe" --title "WindowResizer 0.1.0" --notes "首个公开版本：自由分辨率、可选居中、快捷分辨率与仅居中。"
```
