# 在電腦上測試網頁版的內容：同一份程式，用 -web / -web -phone 啟動。先跑過 make_web.ps1 才有預算好的資料。
# 例：test_web.ps1 -Runs 'phone:a','web:d','ipad:a'
param([string[]]$Runs = @('web:a', 'phone:a', 'ipad:a'), [string]$Work = 'C:\ting\web_build', [int]$Max = 3, [switch]$SkipBuild)
$web = "$PSScriptRoot\MinguoRider\Assets\Resources\Web"; $exe = "$PSScriptRoot\Build_webtest\MinguoRider.exe"; $baked = 'Nav.asset', 'map.png', 'shore.bytes', 'prov.bytes'
if (-not $SkipBuild) { foreach ($f in $baked) { Copy-Item "$Work\baked\$f", "$Work\baked\$f.meta" $web -Force }; & "$PSScriptRoot\build_and_test.ps1" -Dir "$PSScriptRoot\Build_webtest" -SkipTest | Select-Object -Last 2; foreach ($f in $baked) { Remove-Item "$web\$f", "$web\$f.meta" } }
$size = @{ web = 1600, 900, '-web'; phone = 1600, 740, '-web -phone'; ipad = 1200, 900, '-web -phone' }; $live = @()
foreach ($r in $Runs) {
    while (@($live | Where-Object { -not $_.p.HasExited }).Count -ge $Max) { Start-Sleep -Milliseconds 500 }; $k, $part = $r -split ':'; $s = $size[$k]; $d = "$PSScriptRoot\Build_webtest\test\$k`_$part"; if (Test-Path $d) { Remove-Item "$d\*" }; New-Item -ItemType Directory -Force $d | Out-Null
    $p = Start-Process $exe -ArgumentList "-autotest -part $part -out `"$d`" -screen-fullscreen 0 -screen-width $($s[0]) -screen-height $($s[1]) -logFile `"$d\player.log`" $($s[2])" -PassThru; $null = $p.Handle; $live += [pscustomobject]@{ p = $p; d = $d; r = $r; part = $part; t = Get-Date }
}
foreach ($j in $live) { $left = 300000 - ((Get-Date) - $j.t).TotalMilliseconds; if (-not $j.p.WaitForExit([Math]::Max(1000, [int]$left))) { $j.p.Kill(); "$($j.r) TIMEOUT" }; "== $($j.r)"; if (Test-Path "$($j.d)\test_$($j.part).txt") { Get-Content "$($j.d)\test_$($j.part).txt" -Encoding utf8 | Where-Object { $_ -match '^\s*FAIL|RESULT' } } else { "沒有結果" } }