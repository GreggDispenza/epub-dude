# Saves a PNG of the EPUB Dude main window (exact frame, no drop shadow).  Usage: capture-window.ps1 -Out file.png
# -NoActivate leaves the focus alone (e.g. to capture an open menu). -ProcessId picks one EPUB Dude (default: the first).
param([Parameter(Mandatory)][string]$Out, [switch]$NoActivate, [int]$ProcessId = 0)
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System; using System.Collections.Generic; using System.Runtime.InteropServices;
public class Win {
  public delegate bool EnumProc(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc f, IntPtr l);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int s);
  public struct RECT { public int L, T, R, B; }
  // the largest visible top-level window of the process = the main window
  public static IntPtr MainWindowOf(uint pid) {
    IntPtr best = IntPtr.Zero; long area = 0;
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p);
      if (p == pid && IsWindowVisible(h)) { RECT r; DwmGetWindowAttribute(h, 9, out r, 16);
        long a = (long)(r.R - r.L) * (r.B - r.T); if (a > area) { area = a; best = h; } }
      return true; }, IntPtr.Zero);
    return best;
  }
}
'@
[Win]::SetProcessDPIAware() | Out-Null
$p = if ($ProcessId) { Get-Process -Id $ProcessId } else { Get-Process EpubDude | Select-Object -First 1 }
$h = [Win]::MainWindowOf([uint32]$p.Id)
if (-not $NoActivate) { [Win]::SetForegroundWindow($h) | Out-Null; Start-Sleep -Milliseconds 700 }
$r = New-Object Win+RECT
[Win]::DwmGetWindowAttribute($h, 9, [ref]$r, 16) | Out-Null
$bmp = New-Object System.Drawing.Bitmap ($r.R - $r.L), ($r.B - $r.T)
[System.Drawing.Graphics]::FromImage($bmp).CopyFromScreen($r.L, $r.T, 0, 0, $bmp.Size)
$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
"{0} ({1}x{2})" -f (Split-Path $Out -Leaf), $bmp.Width, $bmp.Height
