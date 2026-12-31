using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using WindowResizer.Application.Ports;

namespace WindowResizer.Platform.Updates
{
    internal sealed class PowerShellUpdateInstaller : IUpdateInstaller
    {
        private readonly string installDirectory;
        private readonly string restartExecutablePath;

        public PowerShellUpdateInstaller(string installDirectory, string restartExecutablePath)
        {
            this.installDirectory = installDirectory;
            this.restartExecutablePath = restartExecutablePath;
        }

        public void StartInstall(string installerPath)
        {
            string updateDir = Path.GetDirectoryName(installerPath);
            string scriptPath = Path.Combine(updateDir, "apply-update.ps1");
            string logPath = Path.Combine(updateDir, "install.log");
            string script = BuildApplyScript(Process.GetCurrentProcess().Id, installerPath,
                installDirectory, restartExecutablePath, logPath);

            // 写 UTF-8 带 BOM，确保 Windows PowerShell 5.1 正确识别含中文的路径
            byte[] body = Encoding.UTF8.GetBytes(script);
            byte[] all = new byte[body.Length + 3];
            all[0] = 0xEF; all[1] = 0xBB; all[2] = 0xBF;
            Buffer.BlockCopy(body, 0, all, 3, body.Length);
            File.WriteAllBytes(scriptPath, all);

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),
                "WindowsPowerShell", "v1.0", "powershell.exe");
            psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + scriptPath + "\"";
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            // 继承当前权限，避免二次 UAC 弹窗；安装器本身为 per-user 安装
            Process.Start(psi);
        }

        internal static string BuildSilentInstallArgs(string targetDir)
        {
            // Inno Setup 静默参数：禁止覆盖询问、禁止重启电脑、固定当前安装目录、由我们接管启动（不触发 [Run] 重复启动）
            return "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /NOCANCEL /DIR=\"" +
                targetDir.TrimEnd('\\') + "\"";
        }

        private static string QuotePs(string value)
        {
            return "'" + (value ?? "").Replace("'", "''") + "'";
        }

        // PowerShell 引导脚本：等待旧 PID 退出（最多 60 秒）→ 运行静默安装到当前目录 → 成功后启动新版；失败则重新拉起原程序，绝不让用户丢软件。
        internal static string BuildApplyScript(int processId, string installerPath, string installDir,
            string restartExePath, string logPath)
        {
            string logArg = "/LOG=" + logPath;
            StringBuilder sb = new StringBuilder();
            sb.Append("$ErrorActionPreference = 'Continue'\r\n");
            sb.Append("$pidToWait = ").Append(processId).Append("\r\n");
            sb.Append("$deadline = (Get-Date).AddSeconds(60)\r\n");
            sb.Append("while ((Get-Date) -lt $deadline) {\r\n");
            sb.Append("  $p = Get-Process -Id $pidToWait -ErrorAction SilentlyContinue\r\n");
            sb.Append("  if (-not $p) { break }\r\n");
            sb.Append("  Start-Sleep -Milliseconds 300\r\n");
            sb.Append("}\r\n");
            sb.Append("Start-Sleep -Milliseconds 500\r\n");
            sb.Append("$setup = ").Append(QuotePs(installerPath)).Append("\r\n");
            sb.Append("$argList = @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/NOCANCEL', ").Append(
                QuotePs("/DIR=" + installDir.TrimEnd('\\'))).Append(", ").Append(QuotePs(logArg)).Append(")\r\n");
            sb.Append("$proc = Start-Process -FilePath $setup -ArgumentList $argList -Wait -PassThru\r\n");
            sb.Append("$rc = $proc.ExitCode\r\n");
            sb.Append("$target = Join-Path ").Append(QuotePs(installDir)).Append(" 'WindowResizer.exe'\r\n");
            sb.Append("if ($rc -eq 0 -and (Test-Path -LiteralPath $target)) { Start-Process -FilePath $target }\r\n");
            sb.Append("elseif (Test-Path -LiteralPath ").Append(QuotePs(restartExePath)).Append(") { Start-Process -FilePath ")
              .Append(QuotePs(restartExePath)).Append(" }\r\n");
            sb.Append("Remove-Item -LiteralPath (Split-Path -Parent $setup) -Recurse -Force -ErrorAction SilentlyContinue\r\n");
            sb.Append("exit $rc\r\n");
            return sb.ToString();
        }
    }
}
