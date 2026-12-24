param($o,$shots,$w,$h,$fps,$ss='1',$max=2,[switch]$sheet,[switch]$ui)
New-Item -ItemType Directory -Force $o | Out-Null; $run=@()
foreach($g in $shots -split ','){ $q="$o\p_$g"; New-Item -ItemType Directory -Force $q | Out-Null; while(@($run | ? { -not $_.HasExited }).Count -ge $max){ Start-Sleep -Milliseconds 300 }
 $p=Start-Process C:\ting\game_hd\Build_hd3\MinguoRider.exe -ArgumentList '-film','-out',"`"$q`"",$(if($g.Length -gt 1){'-list'}else{'-shots'}),$g,'-w',$w,'-h',$h,'-fps',$fps,'-ss',$ss,'-ffmpeg','C:\ffmpeg\bin\ffmpeg.exe','-screen-fullscreen','0','-screen-width',$(if($ui){'1920'}else{'640'}),'-screen-height',$(if($ui){'1080'}else{'360'}),$(if($ui){'-ui'}else{'-noui'}),'-logFile',"`"$q\player.log`"" -PassThru; $null=$p.Handle; $run+=$p }
foreach($p in $run){ if(-not $p.WaitForExit(560000)){ "timeout $($p.Id)"; $p.Kill() } }
Get-ChildItem $o -Recurse -Filter film.txt | % { Get-Content $_.FullName -Encoding UTF8 }
if($sheet){ foreach($f in Get-ChildItem $o -Recurse -Filter *.mp4){ & C:\ffmpeg\bin\ffmpeg.exe -y -loglevel error -i $f.FullName -vf "fps=1,scale=240:-2,tile=8x1" -frames:v 1 "$o\$($f.BaseName).jpg" }
 $l=@(Get-ChildItem "$o\?_*.jpg" | % FullName); $a=@(); $l | % { $a+='-i'; $a+=$_ }; $f=(0..($l.Count-1) | % { "[$_]scale=1920:-1[v$_];" }) -join ''; $f+=((0..($l.Count-1) | % {"[v$_]"}) -join '')+"vstack=$($l.Count)"; & C:\ffmpeg\bin\ffmpeg.exe -y -loglevel error @a -filter_complex $f "$o\sheet.jpg" }
