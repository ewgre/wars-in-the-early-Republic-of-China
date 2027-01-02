# 電腦上模擬手機 App 來測試：把網頁資料和 Android 素材暫時放進專案，輸出到 Build_app，再全部拿掉。
param([string]$Baked = 'C:\ting\web_build\baked', [string]$Dir = "$PSScriptRoot\Build_app")
$res = "$PSScriptRoot\MinguoRider\Assets\Resources"; $put = @()
try {
    foreach ($f in 'Nav.asset', 'map.png', 'shore.bytes', 'prov.bytes') { foreach ($x in '', '.meta') { Copy-Item "$Baked\$f$x" "$res\Web" -Force -ErrorAction Stop; $put += "$res\Web\$f$x" } }
    foreach ($f in Get-ChildItem "$PSScriptRoot\android_assets\Resources" -Recurse -File) { $to = $res + $f.FullName.Substring("$PSScriptRoot\android_assets\Resources".Length); Copy-Item -LiteralPath $f.FullName -Destination $to -Force -ErrorAction Stop; $put += $to }
    & "$PSScriptRoot\build_and_test.ps1" -Dir $Dir -SkipTest 2>$null | Select-String 'error|BUILD |exit'
} finally { foreach ($f in $put) { Remove-Item -LiteralPath $f -Force -ErrorAction SilentlyContinue } }