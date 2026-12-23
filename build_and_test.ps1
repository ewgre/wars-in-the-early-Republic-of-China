# 輸出 Windows 遊戲並執行自動測試。-SkipBuild 只測試；-SkipTest 只輸出。
param([switch]$SkipBuild, [switch]$SkipTest, [string]$Dir = "$PSScriptRoot\Build", [string]$Out = "$Dir\test", [string]$Parts = "abcdefghijkmnopqrstuvwxy", [int]$Max = 9)      # Max：同時最多幾個；你正在玩的時候用 3
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.0.44f1\Editor\Unity.exe'
New-Item -ItemType Directory -Force $Out | Out-Null
if (-not $SkipBuild) {
    $env:MINGUO_OUT = $Dir; $log = "$Out\build.log"
    $p = Start-Process $unity -ArgumentList '-batchmode', '-quit', '-projectPath', "`"$PSScriptRoot\MinguoRider`"", '-executeMethod', 'Build.Windows', '-logFile', "`"$log`"" -PassThru; $null = $p.Handle; $p.WaitForExit()      # 不用 -Wait：它會連 Unity 留下的子程序一起等
    Select-String -Path $log -Pattern 'error CS|Shader error|^BUILD |No valid Unity|Aborting batchmode' | Select-Object -First 25 -ExpandProperty Line
    "Unity exit $($p.ExitCode)"
    if ($p.ExitCode -ne 0) { exit 1 }
}
if (-not $SkipTest) {
    $exe = "$Dir\MinguoRider.exe"; $list = $Parts.ToCharArray() | ForEach-Object { "$_" }
    $live = @(); $run = foreach ($k in $list) {
        while (@($live | Where-Object { -not $_.HasExited }).Count -ge $Max) { Start-Sleep -Milliseconds 300 }
        Remove-Item "$Out\test_$k.txt" -ErrorAction Ignore
        $q = Start-Process $exe -ArgumentList '-autotest', '-part', $k, '-out', "`"$Out`"", '-screen-fullscreen', '0', '-screen-width', '1600', '-screen-height', '900', '-logFile', "`"$Out\player_$k.log`"" -PassThru
        if ($Max -lt 9) { try { $q.PriorityClass = 'BelowNormal' } catch {} }
        $live += $q; $q
    }
    foreach ($r in $run) { if (-not $r.WaitForExit(240000)) { "逾時，結束測試程序 $($r.Id)"; $r.Kill() } }
    foreach ($k in $list) { "--- 測試 $k"; Get-Content "$Out\test_$k.txt" -Encoding utf8 -ErrorAction Ignore }
}
