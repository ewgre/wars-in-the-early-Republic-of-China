# 把 WebGL 輸出壓縮、切段（GitHub 單檔上限 100 MB），放進網站資料夾的 play\。
param([Parameter(Mandatory)][string]$Site, [string]$Work = 'C:\ting\web_build', [string[]]$Tex = @('dxt', 'astc'))
$enc = New-Object Text.UTF8Encoding $false; $play = "$Site\play"; New-Item -ItemType Directory -Force $play | Out-Null; $all = @(); $v = Get-Date -Format 'yyyyMMddHHmm'
foreach ($t in $Tex) {
    if (-not (Test-Path "$Work\$t\Build\$t.wasm")) { continue }; $dir = "$play\$t"; if (Test-Path $dir) { Remove-Item "$dir\*.bin" }; New-Item -ItemType Directory -Force $dir | Out-Null; $set = @()
    foreach ($n in @(@('loader', "$t.loader.js"), @('framework', "$t.framework.js"), @('wasm', "$t.wasm"), @('data', "$t.data"))) {
        $m = New-Object IO.MemoryStream; $z = New-Object IO.Compression.GZipStream $m, ([IO.Compression.CompressionLevel]::Optimal), $true; $f = [IO.File]::OpenRead("$Work\$t\Build\$($n[1])"); $f.CopyTo($z); $f.Close(); $z.Close(); $b = $m.ToArray(); $parts = @(); $max = 24MB
        for ($i = 0; $i * $max -lt $b.Length; $i++) { $len = [Math]::Min($max, $b.Length - $i * $max); $o = [IO.File]::Create("$dir\$($n[0])$i.bin"); $o.Write($b, $i * $max, $len); $o.Close(); $parts += "{`"url`":`"$t/$($n[0])$i.bin?$v`",`"size`":$len}" }
        $set += "`"$($n[0])`":[$($parts -join ',')]"; "$t $($n[0]) $([Math]::Round($b.Length / 1MB, 1)) MB x$($parts.Count)"
    }
    $all += "`"$t`":{$($set -join ',')}"
}
$dl = @(Get-ChildItem "$Site\dl\win*.bin"); $size = ($dl | Measure-Object Length -Sum).Sum; $mb = [Math]::Round($size / 1MB); $webmb = [Math]::Round((Get-ChildItem "$play\dxt\*.bin" | Measure-Object Length -Sum).Sum / 1e6)
function Put-Page($from, $to) { $x = [IO.File]::ReadAllText("$PSScriptRoot\$from").Replace("__VERSION__", $v).Replace("__FILES__", "{$($all -join ",")}").Replace("__SIZE__", "$size").Replace("__COUNT__", "$($dl.Count)").Replace("__MB__", "$mb").Replace("__WEBMB__", "$webmb"); [IO.File]::WriteAllText("$Site\$to", $x, $enc) }
Put-Page "play.html" "play\index.html"; Put-Page "home.html" "index.html"; Put-Page "site.js" "site.js"; New-Item -ItemType Directory -Force "$Site\en" | Out-Null; Put-Page "en.html" "en\index.html"; Copy-Item "$PSScriptRoot\en_cover.jpg" "$Site\en\cover.jpg" -Force; Copy-Item "$PSScriptRoot\sitemap.xml" $Site -Force
Copy-Item "$PSScriptRoot\net.js", "$PSScriptRoot\icon180.png", "$PSScriptRoot\icon512.png", "$PSScriptRoot\app.webmanifest" $play -Force
