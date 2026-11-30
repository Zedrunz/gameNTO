Add-Type -AssemblyName System.Drawing
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class M2 {
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint dx, uint dy, uint d, IntPtr e);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
  public struct R { public int L,T,Ri,B; }
}
"@
$p = Get-Process gameNTO | Select-Object -First 1
$r = New-Object M2+R
[M2]::GetWindowRect($p.MainWindowHandle, [ref]$r) | Out-Null
$w = $r.Ri-$r.L; $h = $r.B-$r.T
function Click($x,$y){ [M2]::SetCursorPos($x,$y) | Out-Null; Start-Sleep -Milliseconds 180; [M2]::mouse_event(2,0,0,0,[IntPtr]::Zero); Start-Sleep -Milliseconds 70; [M2]::mouse_event(4,0,0,0,[IntPtr]::Zero) }
function Drag($x1,$y1,$x2,$y2){ [M2]::SetCursorPos($x1,$y1) | Out-Null; Start-Sleep -Milliseconds 120; [M2]::mouse_event(2,0,0,0,[IntPtr]::Zero); Start-Sleep -Milliseconds 120; $steps=24; for($i=1;$i -le $steps;$i++){ [M2]::SetCursorPos([int]($x1+($x2-$x1)*$i/$steps),[int]($y1+($y2-$y1)*$i/$steps)) | Out-Null; Start-Sleep -Milliseconds 20 }; [M2]::mouse_event(4,0,0,0,[IntPtr]::Zero) }
function Shot($name){ $bmp = New-Object System.Drawing.Bitmap $w,$h; $g=[System.Drawing.Graphics]::FromImage($bmp); $hdc=$g.GetHdc(); [M2]::PrintWindow($p.MainWindowHandle,$hdc,2) | Out-Null; $g.ReleaseHdc($hdc); $bmp.Save("D:\Unit\gameNTO\docs\night\img\$name.png",[System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose() }
Shot "intro"
Click 1220 714
Start-Sleep -Milliseconds 1300
Shot "play1"
Drag 640 480 940 480
Start-Sleep -Milliseconds 700
Shot "play2"
Click 1404 968
Start-Sleep -Milliseconds 600
Shot "play3"
