# 把原始碼做成可以玩的遊戲，做好後自動打開。用法：在檔案總管對「做成遊戲.bat」點兩下。
param([string]$Unity = '', [switch]$NoRun)
$ver = '6000.0.44f1'
$project = Join-Path $PSScriptRoot 'MinguoRider'; $out = Join-Path $PSScriptRoot 'Build'; $log = Join-Path $out 'build.log'
Write-Host '民國亂世：從原始碼做成遊戲' -ForegroundColor Yellow

if (-not (Test-Path (Join-Path $project 'ProjectSettings'))) { Write-Host '找不到 MinguoRider 專案。請先把下載的 ZIP 完整解壓縮，再執行。' -ForegroundColor Red; exit 1 }
$find = @($Unity, "$env:ProgramFiles\Unity\Hub\Editor\$ver\Editor\Unity.exe")
$more = Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json'      # 在 Unity Hub 改過安裝位置的人
if (Test-Path $more) { $p = (Get-Content $more -Raw).Trim().Trim('"') -replace '\\\\', '\'; if ($p) { $find += (Join-Path $p "$ver\Editor\Unity.exe") } }
$exe = $find | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
if (-not $exe) {
    Write-Host "找不到 Unity $ver。" -ForegroundColor Red
    Write-Host '請先安裝 Unity Hub 和這個版本的 Unity，步驟寫在 README 的「從原始碼做成遊戲」。'
    exit 1
}
if (Test-Path (Join-Path $project 'Temp\UnityLockfile')) { Write-Host '如果 Unity 正開著這個專案，請先關掉。' -ForegroundColor Yellow }

New-Item -ItemType Directory -Force $out | Out-Null
Write-Host "使用 $exe"
Write-Host '開始製作。第一次要匯入素材，大約 5 到 15 分鐘，視窗不動是正常的，請不要關掉。'
$env:MINGUO_OUT = $out
$p = Start-Process $exe -ArgumentList '-batchmode', '-quit', '-projectPath', "`"$project`"", '-executeMethod', 'Build.Windows', '-logFile', "`"$log`"" -PassThru
while (-not $p.WaitForExit(5000)) { Write-Host '.' -NoNewline }
Write-Host ''
$game = Join-Path $out 'MinguoRider.exe'
if ($p.ExitCode -ne 0 -or -not (Test-Path $game)) {
    Write-Host '製作失敗。' -ForegroundColor Red
    if (Select-String -Path $log -Pattern 'No valid Unity|license' -Quiet) { Write-Host '看起來是 Unity 授權的問題：請打開 Unity Hub 登入，到「偏好設定 → 授權」加入免費的個人授權，再試一次。' }
    Write-Host "詳細紀錄：$log"; exit 1
}
Write-Host "完成！遊戲在 $game" -ForegroundColor Green
if (-not $NoRun) { Start-Process $game }