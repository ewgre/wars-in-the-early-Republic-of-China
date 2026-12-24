# 輸出網頁版（電腦與手機各一份貼圖格式）。專案會複製到 -Work，不會動到 Windows 版的專案。
param([string]$Work = 'C:\ting\web_build', [string[]]$Tex = @('dxt', 'astc'), [switch]$SkipBake)
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.0.44f1\Editor\Unity.exe'; $src = "$PSScriptRoot\MinguoRider"; $web = "$src\Assets\Resources\Web"; $keep = "$Work\baked"
New-Item -ItemType Directory -Force "$Work\project", $keep | Out-Null
function Run($project, $method, $log, $more) {
    $p = Start-Process $unity -ArgumentList (@('-batchmode', '-quit', '-projectPath', "`"$project`"", '-executeMethod', $method, '-logFile', "`"$log`"") + $more) -PassThru; $null = $p.Handle; $p.WaitForExit()
    Select-String $log -Pattern 'error CS|Shader error|^BUILD |^OUT |^ASSET |^SHRINK |No valid Unity|Aborting batchmode|error:' -CaseSensitive -Encoding utf8 | Select-Object -First 60 -ExpandProperty Line; "$method exit $($p.ExitCode)"; if ($p.ExitCode -ne 0) { exit 1 }
}
$baked = 'Nav.asset', 'map.png', 'shore.bytes', 'prov.bytes', 'light.png', 'Surf_A.jpg', 'Surf_N.jpg', 'Arch'
if (-not $SkipBake) {      # 先在電腦上把海岸、地圖、導航算好，再搬到副本
    Run $src 'WebBuild.Bake' "$Work\bake.log" @(); if (Test-Path "$keep\Arch") { Remove-Item "$keep\Arch" -Recurse }; foreach ($f in $baked) { Move-Item "$web\$f", "$web\$f.meta" $keep -Force }
}
robocopy $src "$Work\project" /MIR /XD Library Temp Logs obj UserSettings HD2 /NFL /NDL /NJH /NJS | Out-Null
$rich = 'light.png', 'Surf_A.jpg', 'Surf_N.jpg', 'Arch'; $to = "$Work\project\Assets\Resources\Web"      # 這些只有電腦瀏覽器用，手機版不放
foreach ($t in $Tex) {
    foreach ($f in $baked) { if (Test-Path "$to\$f") { Remove-Item "$to\$f", "$to\$f.meta" -Recurse -Force }; if ($t -ne 'astc' -or $rich -notcontains $f) { Copy-Item "$keep\$f", "$keep\$f.meta" $to -Recurse -Force } }
    $env:MINGUO_TEX = $t; $env:MINGUO_OUT = "$Work\$t"; Run "$Work\project" 'WebBuild.Player' "$Work\build_$t.log" @('-buildTarget', 'WebGL') }
exit 0
