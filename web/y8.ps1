# 做 Y8 專用版：跟網站用同一份遊戲，另外產生沒有外部連結的頁面，壓成可以上傳的 zip。
# 用法：y8.ps1 [-App 編號] [-Game 編號]   編號在 Y8 後台的 SDK Initialization
param([string]$App = '', [string]$Game = '', [string]$Out = 'C:\ting\2成品\民國亂世\廣告平台\Y8版')
$ErrorActionPreference = 'Stop'; $enc = New-Object Text.UTF8Encoding $false; $tmp = "$env:TEMP\minguo_y8"
if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }; New-Item -ItemType Directory -Force $tmp | Out-Null
& "$PSScriptRoot\pack.ps1" -Site $tmp | Out-Null
$x = [IO.File]::ReadAllText("$tmp\play\index.html")
function Swap([string]$pattern, [string]$to, [string]$what) { $n = [regex]::Matches($script:x, $pattern).Count; if ($n -lt 1) { throw "找不到要改的地方：$what" }; $script:x = [regex]::Replace($script:x, $pattern, $to.Replace('$', '$$')) }
Swap '<meta name="sprocade-verify"[^>]*>' '' '驗證碼'
Swap '<title>[^<]*</title>' '<title>Warlords of the Republic</title><script src="https://cdn.y8.com/minimal-sdk/2-0/y8.min.js" async></script>' '標題'
Swap '<meta (property="og:|name="twitter:)[^>]*>' '' '分享卡'
Swap '<link rel="(manifest|apple-touch-icon)"[^>]*>' '' '主畫面圖示'
Swap '<nav class="links">.*?</nav>' '' '社群連結'
Swap '<a class="gold" data-support[^>]*></a>' '' '贊助按鈕'
Swap '<button[^>]*data-full[^>]*>[^<]*</button>' '' 'iPhone 全螢幕'
Swap '\.\./siege\.jpg' 'siege.jpg' '背景圖'
Swap '<script src="\.\./site\.js[^"]*"></script>' '<script src="site.js"></script><script src="y8.js"></script>' '共用程式'
Swap '<script src="net\.js[^"]*">' '<script src="net.js">' '連線程式'
Swap "if\(phone&&\(/Barcelona" "if(false&&(/Barcelona" 'App 內建瀏覽器'
Swap 'async function fresh\(\)\{.*?return false\}' 'async function fresh(){return false}' '自動換新版'
Swap "const count=k=>\{.*?\};(?=\r?\n)" 'const count=()=>{};' '計數'
Swap "if\(!gl\)return;if\(failed" "if(!gl)return;minguoBreak('start');if(failed" '開始按鈕'
Swap "addEventListener\('beforeunload'.*?\);(?=\r?\n)" '' '離開提醒'
$bad = [regex]::Matches($x, 'https?://[^"''` )<]+') | ForEach-Object Value | Where-Object { $_ -notmatch 'cdn\.y8\.com' -and $_ -notmatch '^https\?' }; if ($bad) { throw "還有外部網址：$($bad -join ', ')" }
$s = [regex]::Replace([IO.File]::ReadAllText("$tmp\site.js"), "const SUPPORT_URL='[^']*'", "const SUPPORT_URL=''"); $s = [regex]::Replace($s, "sn:'[^']*'", "sn:''"); if ($s -match 'bobaboba') { throw '贊助網址沒清乾淨' }
if (Test-Path $Out) { Get-ChildItem $Out -Force | Remove-Item -Recurse -Force }; New-Item -ItemType Directory -Force $Out | Out-Null
[IO.File]::WriteAllText("$Out\index.html", $x, $enc); [IO.File]::WriteAllText("$Out\site.js", $s, $enc)
[IO.File]::WriteAllText("$Out\y8.js", [IO.File]::ReadAllText("$PSScriptRoot\y8.js").Replace('__APP__', $App).Replace('__GAME__', $Game), $enc)
Copy-Item "$tmp\play\net.js", "$tmp\play\icon512.png", "$tmp\play\dxt", "$tmp\play\astc" $Out -Recurse; Copy-Item 'C:\ting\民國亂世_工具\site\siege.jpg' $Out
$zip = "$(Split-Path $Out)\Y8版.zip"; if (Test-Path $zip) { Remove-Item $zip }
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem; $z = [IO.Compression.ZipFile]::Open($zip, 'Create'); $base = (Get-Item $Out).FullName
foreach ($f in Get-ChildItem $Out -Recurse -File) { [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $f.FullName, $f.FullName.Substring($base.Length + 1).Replace('\', '/'), 'Fastest') | Out-Null }; $z.Dispose()
Remove-Item $tmp -Recurse -Force; "Y8版 $([Math]::Round((Get-Item $zip).Length / 1MB, 1)) MB　App=$([bool]$App)　廣告=$([bool]$Game)"
