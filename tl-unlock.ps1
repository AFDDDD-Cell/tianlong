# 天龙启动器 v11.7 验证绕过 —— 主窗口解锁器
# 用法:
#   powershell -ExecutionPolicy Bypass -File tl-unlock.ps1
#   powershell -ExecutionPolicy Bypass -File tl-unlock.ps1 -Exe "D:\tl\天龙启动器 v11.7_ok.exe"
# 参数:
#   -Exe        启动器路径(不填则使用脚本同目录的 天龙启动器 v11.7_ok.exe)
#   -NoStart    只解锁已在运行的进程, 不重新启动
#   -KeepLogin  不隐藏"验证登陆"窗口(默认隐藏)
#   -Watch      解锁后持续守护(N秒), 防止程序把主窗口重新藏起来

param(
  [string]$Exe = '',
  [int]$ProcessId = 0,
  [switch]$NoStart,
  [switch]$KeepLogin,
  [int]$Watch = 12
)

$ErrorActionPreference = 'Stop'

$cs = @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

public static class TLUnlock
{
    public delegate bool EnumProc(IntPtr h, IntPtr p);

    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr p);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr parent, EnumProc cb, IntPtr p);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindowEnabled(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern bool EnableWindow(IntPtr h, bool on);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr h, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SendMessageW(IntPtr h, uint msg, IntPtr w, IntPtr l);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int L, T, R, B; }

    public class W
    {
        public IntPtr H;
        public string Cls;
        public string Title;
        public bool Vis;
        public bool En;
        public int Wd;
        public int Ht;
    }

    public static List<W> Tops(int pid)
    {
        List<W> list = new List<W>();
        EnumWindows(delegate(IntPtr h, IntPtr p)
        {
            uint wp;
            GetWindowThreadProcessId(h, out wp);
            if (wp == (uint)pid)
            {
                StringBuilder t = new StringBuilder(512); GetWindowTextW(h, t, 512);
                StringBuilder c = new StringBuilder(256); GetClassNameW(h, c, 256);
                RECT r; GetWindowRect(h, out r);
                W w = new W();
                w.H = h; w.Cls = c.ToString(); w.Title = t.ToString();
                w.Vis = IsWindowVisible(h); w.En = IsWindowEnabled(h);
                w.Wd = r.R - r.L; w.Ht = r.B - r.T;
                list.Add(w);
            }
            return true;
        }, IntPtr.Zero);
        return list;
    }

    public static string CloseMessageBoxes(int pid)
    {
        StringBuilder sb = new StringBuilder();
        List<W> ws = Tops(pid);
        foreach (W w in ws)
        {
            if (w.Title != null && w.Title.IndexOf("温馨提示") >= 0 && w.Vis)
            {
                bool clicked = false;
                EnumChildWindows(w.H, delegate(IntPtr ch, IntPtr p)
                {
                    StringBuilder c = new StringBuilder(256); GetClassNameW(ch, c, 256);
                    if (c.ToString() == "Button")
                    {
                        StringBuilder t = new StringBuilder(128); GetWindowTextW(ch, t, 128);
                        SendMessageW(ch, 0x00F5, IntPtr.Zero, IntPtr.Zero); // BM_CLICK
                        clicked = true;
                        return false;
                    }
                    return true;
                }, IntPtr.Zero);
                if (!clicked) PostMessageW(w.H, 0x0010, IntPtr.Zero, IntPtr.Zero); // WM_CLOSE
                sb.Append("关闭提示框(" + w.Title + "); ");
            }
        }
        return sb.ToString();
    }

    public static string Unlock(int pid, bool hideLogin)
    {
        List<W> ws = Tops(pid);
        W main = null;
        W login = null;
        foreach (W w in ws)
        {
            if (w.Cls != "WTWindow") continue;
            if (w.Title == "验证登陆") { login = w; continue; }
            if (w.Title != null && w.Title.IndexOf("温馨提示") >= 0) continue;
            if (w.Wd >= 500 && w.Ht >= 300)
            {
                if (main == null || w.Wd > main.Wd) main = w;
            }
        }
        StringBuilder sb = new StringBuilder();
        if (login != null && hideLogin)
        {
            ShowWindow(login.H, 0); // SW_HIDE
            sb.Append("隐藏验证登陆窗口; ");
        }
        if (main == null) { return sb + "未找到主窗口(WTWindow)"; }
        EnableWindow(main.H, true);
        ShowWindow(main.H, 3);  // SW_MAXIMIZE
        ShowWindow(main.H, 5);  // SW_SHOW
        SetForegroundWindow(main.H);
        sb.Append("解锁主窗口 0x" + main.H.ToInt64().ToString("X") + " [" + main.Title + "] 可见=" + IsWindowVisible(main.H) + " 可用=" + IsWindowEnabled(main.H));
        return sb.ToString();
    }
}
'@
if (-not ('TLUnlock' -as [type])) { Add-Type -TypeDefinition $cs -Language CSharp }

function Find-Launcher {
  Get-Process | Where-Object { $_.ProcessName -like '*天龙启动器*' } | Select-Object -First 1
}

$p = $null
if ($ProcessId -gt 0) { $p = Get-Process -Id $ProcessId -ErrorAction SilentlyContinue }
if (-not $p) { $p = Find-Launcher }

if (-not $p -and -not $NoStart) {
  if (-not $Exe) { $Exe = Join-Path $PSScriptRoot '天龙启动器 v11.7_ok.exe' }
  if (-not (Test-Path $Exe)) { Write-Host "找不到启动器: $Exe" -ForegroundColor Red; exit 1 }
  Write-Host "启动: $Exe"
  Start-Process -FilePath $Exe -WorkingDirectory (Split-Path -Parent $Exe) | Out-Null
  for ($i = 0; $i -lt 60; $i++) {
    Start-Sleep -Milliseconds 500
    $p = Find-Launcher
    if ($p) { break }
  }
}
if (-not $p) { Write-Host "没找到运行中的启动器进程" -ForegroundColor Red; exit 1 }

Write-Host ("进程: {0}  PID={1}" -f $p.ProcessName, $p.Id)

# 等主窗口创建出来(最多 40 秒), 期间顺手点掉"温馨提示"弹框
$deadline = (Get-Date).AddSeconds(40)
$hit = $false
while ((Get-Date) -lt $deadline) {
  $c = [TLUnlock]::CloseMessageBoxes($p.Id)
  $r = [TLUnlock]::Unlock($p.Id, (-not $KeepLogin))
  if ($r -notmatch '未找到主窗口') {
    Write-Host $r -ForegroundColor Green
    $hit = $true
    break
  }
  Start-Sleep -Milliseconds 700
}
if (-not $hit) { Write-Host "超时: 主窗口一直没出现" -ForegroundColor Yellow; exit 2 }

# 程序在启动后还会把"验证登陆"重新显示出来, 所以必须持续压住它
$watchSec = $Watch
if ($watchSec -lt 0) { $watchSec = 0 }
if ($watchSec -gt 0) {
  Write-Host "守护 $watchSec 秒 (压住验证窗口 / 抢焦点 / 关掉提示框)..."
  $end = (Get-Date).AddSeconds($watchSec)
  while ((Get-Date) -lt $end) {
    [void][TLUnlock]::CloseMessageBoxes($p.Id)
    [void][TLUnlock]::Unlock($p.Id, (-not $KeepLogin))
    Start-Sleep -Milliseconds 350
  }
  Write-Host "守护结束"
}
Write-Host "完成。主窗口已解锁。" -ForegroundColor Green
