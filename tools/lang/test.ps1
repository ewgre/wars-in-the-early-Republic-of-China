# 用指定語言跑自動測試並截圖。例：test.ps1 -Runs 'en:n','ja:n'      沒翻到的句子列在最後
param([string[]]$Runs, [int]$Max = 4, [string]$Dir = "$PSScriptRoot\..\..\Build_hd3")
$Dir = (Resolve-Path $Dir).Path; $live = @(); $all = foreach ($r in $Runs) {
    $g, $k = $r.Split(':'); $out = "$Dir\test\$g"; New-Item -ItemType Directory -Force $out | Out-Null; while (@($live | Where-Object { -not $_.HasExited }).Count -ge $Max) { Start-Sleep -Milliseconds 300 }
    Remove-Item "$out\test_$k.txt" -ErrorAction Ignore; $q = Start-Process "$Dir\MinguoRider.exe" -ArgumentList '-autotest', '-lang', $g, '-part', $k, '-out', "`"$out`"", '-screen-fullscreen', '0', '-screen-width', '1600', '-screen-height', '900', '-logFile', "`"$out\player_$k.log`"" -PassThru; $null = $q.Handle; try { $q.PriorityClass = 'BelowNormal' } catch {}
    $live += $q; [pscustomobject]@{ p = $q; r = $r; out = $out; k = $k }
}
foreach ($x in $all) { if (-not $x.p.WaitForExit(240000)) { "逾時 $($x.r)"; $x.p.Kill() }; Get-Content "$($x.out)\test_$($x.k).txt" -Encoding utf8 -ErrorAction Ignore | Where-Object { $_ -match 'FAIL|RESULT' } | ForEach-Object { "$($x.r) $_" } }
"--- 沒翻到"; $all | ForEach-Object { Get-Content "$($_.out)\player_$($_.k).log" -Encoding utf8 | Where-Object { $_ -match '^LANGMISS|Exception' } } | Sort-Object -Unique
