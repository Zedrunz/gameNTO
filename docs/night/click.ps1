Add-Type -AssemblyName System.Drawing
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class M {
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint dx, uint dy, uint d, IntPtr e);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
  public struct R { public int L,T,Ri,B; }
}
"@
$p = Get-Process gameNTO | Select-Object -First 1
$r = New-Object M+R
[M]::GetWindowRect($p.MainWindowHandle, [ref]$r) | Out-Null
Write-Output ("rect " + $r.L + "," + $r.T + " " + ($r.Ri-$r.L) + "x" + ($r.B-$r.T))
function Click($x,$y){ [M]::SetCursorPos($x,$y) | Out-Null; Start-Sleep -Milliseconds 150; [M]::mouse_event(2,0,0,0,[IntPtr]::Zero); Start-Sleep -Milliseconds 60; [M]::mouse_event(4,0,0,0,[IntPtr]::Zero) }
function Shot($name){ $w=$r.Ri-$r.L; $h=$r.B-$r.T; $bmp = New-Object System.Drawing.Bitmap $w,$h; $g=[System.Drawing.Graphics]::FromImage($bmp); $hdc=$g.GetHdc(); [M]::PrintWindow($p.MainWindowHandle,$hdc,2) | Out-Null; $g.ReleaseHdc($hdc); $bmp.Save("D:\Unit\gameNTO\docs\night\img\$name.png",[System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose() }
Click 1220 714
Start-Sleep -Milliseconds 1200
Shot "shot2"
Start-Sleep -Milliseconds 500
Shot "shot3"
