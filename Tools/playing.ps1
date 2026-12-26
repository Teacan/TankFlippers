# Is somebody playing or watching something on this PC right now? Prints "yes" or "no", changes nothing.
# yes = a full-screen program is in front, a program holds the mouse inside its window, or a Steam game is running (perhaps somebody only looks
# something up and goes back to it).
Add-Type -Name P -Namespace TF -MemberDefinition @'
[StructLayout(LayoutKind.Sequential)] public struct R { public int l, t, r, b; }
[DllImport("user32.dll")] public static extern bool GetClipCursor(out R r);
[DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
[DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int s);
'@
$r = New-Object TF.P+R
[void][TF.P]::GetClipCursor([ref]$r)
$held = ($r.r - $r.l) -lt [TF.P]::GetSystemMetrics(78) -or ($r.b - $r.t) -lt [TF.P]::GetSystemMetrics(79)
$s = 0
[void][TF.P]::SHQueryUserNotificationState([ref]$s)
$steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).RunningAppID
if ($held -or $s -in 2, 3, 4 -or $steam) { 'yes' } else { 'no' }
