# 輸出 Android 版：minguo.aab 上傳 Google Play，minguo.apk 直接裝到手機。專案會複製到 -Work，不會動到 Windows 版的專案。
# 地圖、海岸、導航沿用 make_web.ps1 算好的。簽章的鑰匙和密碼放在 -Key 資料夾，不在專案裡。
param([string]$Work = 'C:\ting\android_build', [string]$Baked = 'C:\ting\web_build\baked', [Parameter(Mandatory)][string]$Key, [string]$Tools = 'C:\ting\android_tools', [string]$Ver = '1.0.0', [int]$Code = 1, [string]$Iap = '5.6.2', [switch]$Dev)
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.0.44f1\Editor\Unity.exe'; $src = "$PSScriptRoot\MinguoRider"; $out = if ($Dev) { "$Work\dev" } else { "$Work\out" }
New-Item -ItemType Directory -Force "$Work\project", $out | Out-Null
robocopy $src "$Work\project" /MIR /XD Library Temp Logs obj UserSettings HD2 /NFL /NDL /NJH /NJS | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'Android project copy failed' }
# 和網頁版一樣只帶兩艘戰艦，其餘 HD2 不放進來
$ship = "$Work\project\Assets\Resources\HD2\Ship"; New-Item -ItemType Directory -Force $ship -ErrorAction Stop | Out-Null
$allowed = foreach ($name in 'Iowa', 'Yamato') { foreach ($ext in '.fbx', '_A.png', '_M.png', '_N.png') { foreach ($suffix in '', '.meta') { $leaf = "$name$ext$suffix"; Copy-Item -LiteralPath "$src\Assets\Resources\HD2\Ship\$leaf" -Destination $ship -Force -ErrorAction Stop; "$ship\$leaf" } } }
foreach ($item in Get-ChildItem "$ship\.." -File -Recurse -Force) { if ($item.FullName -notin $allowed -and $item.FullName -ne "${ship}.meta") { throw "Unexpected HD2 asset: $($item.Name)" } }
foreach ($f in 'Nav.asset', 'map.png', 'shore.bytes', 'prov.bytes') { Copy-Item "$Baked\$f", "$Baked\$f.meta" "$Work\project\Assets\Resources\Web" -Force -ErrorAction Stop }
# 衣櫃的素材和 Google Play 內購只有 Android 版才有，所以只加在複製出來的專案。-Iap '' 可以做一個不能買東西的版本
Copy-Item "$PSScriptRoot\android_assets\Resources\*" "$Work\project\Assets\Resources" -Recurse -Force -ErrorAction Stop
if ($Iap) {
    $utf8 = New-Object Text.UTF8Encoding $false; $mf = "$Work\project\Packages\manifest.json"; $json = [IO.File]::ReadAllText($mf); $new = $json -replace '("dependencies"\s*:\s*\{)', "`$1`n    `"com.unity.purchasing`": `"$Iap`","
    if ($new -eq $json) { throw 'manifest.json was not patched' }; [IO.File]::WriteAllText($mf, $new, $utf8); [IO.File]::WriteAllText("$Work\project\Assets\csc.rsp", '-define:MINGUO_IAP', $utf8)
}
$env:MINGUO_IAP = if ($Iap) { '1' } else { '' }; $env:MINGUO_TOOLS = $Tools -replace '\\', '/'; $env:MINGUO_OUT = $out; $env:MINGUO_VER = $Ver; $env:MINGUO_CODE = "$Code"; $env:MINGUO_DEV = if ($Dev) { '1' } else { '' }
$env:MINGUO_KEY = "$Key\minguo.keystore"; $env:MINGUO_PASS = [IO.File]::ReadAllText("$Key\密碼.txt").Trim()
try {
    $log = "$Work\build.log"; $p = Start-Process $unity -ArgumentList '-batchmode', '-quit', '-projectPath', "`"$Work\project`"", '-buildTarget', 'Android', '-executeMethod', 'AndroidBuild.Player', '-logFile', "`"$log`"" -PassThru; $null = $p.Handle; $p.WaitForExit()
} finally { $env:MINGUO_PASS = ''; $env:MINGUO_KEY = '' }
Select-String $log -Pattern 'error CS|Shader error|^BUILD |^SHRINK |No valid Unity|Aborting batchmode|FAILURE|What went wrong|error:|Exception:' -CaseSensitive -Encoding utf8 | Select-Object -First 40 -ExpandProperty Line
Get-ChildItem $out -File | ForEach-Object { "$($_.Name) $([math]::Round($_.Length / 1MB, 1)) MB" }; "exit $($p.ExitCode)"; exit $p.ExitCode
