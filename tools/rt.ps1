param([string]$Parts,[int]$Max=3,[string]$Dir="$PSScriptRoot\..\Build_hd3",[string[]]$More=@())
$Out="$Dir\test"; $exe="$Dir\MinguoRider.exe"; $live=@(); $list=$Parts.Split(',')
$run=foreach($k in $list){ while(@($live|?{-not $_.HasExited}).Count -ge $Max){Start-Sleep -Milliseconds 300}; Remove-Item "$Out\test_$k.txt" -ErrorAction Ignore
 $q=Start-Process $exe -ArgumentList (@('-autotest','-part',$k,'-out',"`"$Out`"",'-screen-fullscreen','0','-screen-width','1600','-screen-height','900','-logFile',"`"$Out\player_$k.log`"")+$More) -PassThru; try{$q.PriorityClass='BelowNormal'}catch{}; $live+=$q; $q }
foreach($r in $run){ if(-not $r.WaitForExit(200000)){"timeout $($r.Id)"; $r.Kill()} }
foreach($k in $list){"--- $k"; $l=Get-Content "$Out\test_$k.txt" -Encoding utf8 -ErrorAction Ignore; if($list.Count -le 2){$l}else{$l|Select-String '^(FAIL|ERROR|CRASH|TIMEOUT|DIAG|RESULT)'|%{$_.Line.Substring(0,[Math]::Min(400,$_.Line.Length))}}}
