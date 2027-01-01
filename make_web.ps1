# 輸出網頁版（電腦與手機各一份貼圖格式）。專案會複製到 -Work，不會動到 Windows 版的專案。
param([string]$Work = 'C:\ting\web_build', [string[]]$Tex = @('dxt', 'astc'), [switch]$SkipBake)
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.0.44f1\Editor\Unity.exe'; $src = "$PSScriptRoot\MinguoRider"; $web = "$src\Assets\Resources\Web"; $keep = "$Work\baked"
New-Item -ItemType Directory -Force "$Work\project", $keep | Out-Null
function Run($project, $method, $log, $more) {
    $p = Start-Process $unity -ArgumentList (@('-batchmode', '-quit', '-projectPath', "`"$project`"", '-executeMethod', $method, '-logFile', "`"$log`"") + $more) -PassThru; $null = $p.Handle; $p.WaitForExit()
    Select-String $log -Pattern 'error CS|Shader error|^BUILD |^OUT |^ASSET |^SHRINK |No valid Unity|Aborting batchmode|error:' -CaseSensitive -Encoding utf8 | Select-Object -First 60 -ExpandProperty Line; "$method exit $($p.ExitCode)"; if ($p.ExitCode -ne 0) { exit 1 }
}
$baked = 'Nav.asset', 'map.png', 'shore.bytes', 'prov.bytes'
if (-not $SkipBake) {      # 先在電腦上把海岸、地圖、導航算好，再搬到副本
    Run $src 'WebBuild.Bake' "$Work\bake.log" @(); foreach ($f in $baked) { Move-Item "$web\$f", "$web\$f.meta" $keep -Force }
}
robocopy $src "$Work\project" /MIR /XD Library Temp Logs obj UserSettings HD2 /NFL /NDL /NJH /NJS | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'Web project copy failed' }
# 網頁版僅帶兩艘戰艦。其餘 HD2 仍排除，來源貼圖與匯入設定不變。
$ship = "$Work\project\Assets\Resources\HD2\Ship"
New-Item -ItemType Directory -Force $ship -ErrorAction Stop | Out-Null
$allowed = foreach ($name in 'Iowa','Yamato') {
    foreach ($ext in '.fbx','_A.png','_M.png','_N.png') {
        foreach ($suffix in '','.meta') {
            $leaf = "$name$ext$suffix"
            Copy-Item -LiteralPath "$src\Assets\Resources\HD2\Ship\$leaf" -Destination $ship -Force -ErrorAction Stop
            "$ship\$leaf"
        }
    }
}
foreach ($item in Get-ChildItem "$ship\.." -File -Recurse -Force) {
    if ($item.FullName -notin $allowed -and $item.FullName -ne "${ship}.meta") { throw "Unexpected web HD2 asset: $($item.Name)" }
}
foreach ($f in $baked) { Copy-Item "$keep\$f", "$keep\$f.meta" "$Work\project\Assets\Resources\Web" -Force }
foreach ($t in $Tex) { $env:MINGUO_TEX = $t; $env:MINGUO_OUT = "$Work\$t"; Run "$Work\project" 'WebBuild.Player' "$Work\build_$t.log" @('-buildTarget', 'WebGL') }
exit 0
