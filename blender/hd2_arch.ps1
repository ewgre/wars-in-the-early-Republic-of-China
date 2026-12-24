# Build second generation architecture in parallel. -Only rebuilds the named models. Rewrites index.txt at the end.
param([string]$Out="$(Split-Path $PSScriptRoot)\MinguoRider\Assets\Resources\HD2\Arch",[string]$Font,[string]$Only='',[int]$Jobs=5,[string]$Blender='C:\ting\game\_tools\blender\blender-4.5.18-windows-x64\blender.exe')
$all='House,House_1,House_2,Hut,Hut_1,ShopA,ShopA_1,ShopA_2,ShopB,ShopB_1,ShopB_2,QilouA,QilouA_1,QilouA_2,QilouB,QilouB_1,QilouB_2,QilouC,QilouC_1,Yanglou,Yanglou_1,Yanglou_2,Temple,Barracks,Mansion,Yamen,Diaolou,Diaolou_1,Stage,Tent,Bunker,Bridge,JHouse,JHouse_1,Tenshu,Torii,Pier,Net,Hay,Lamp,Crate,Jar,Sandbag,Stall,Fence,RuinHouse,RuinHouseB,RuinMud,RuinWall,RuinWallM,RuinLow,RuinLowM,Rubble,RuinColumn,RuinArch,Stupa,VegStall,VegStall_1,VegStall_2,ClothStall,ClothStall_1,FoodStall,FoodStall_1,MeatStall,PotStall,PotStall_1,TeaSet,HandCart,HandCart_1,HandCart_2,Well,Well_1,NoticeBoard,Paifang,Paifang_1,Paifang_2,Paifang_3,Laundry,Laundry_1,Woodpile,JarRow,Barrels,CratePile,FishRack,Shrine,WirePole,Barricade,StreetWork,Wreck,WeaponRack,Trough,Drum,SackPile,PotPlants,Awning,Awning_1,Awning_2,Grave,DrillPost'.Split(',')
$o=$Only.Split(',')
$want=if($Only){$all | Where-Object { $o -contains $_ -or $o -contains $_.Split('_')[0] }}else{$all}
$log=(New-Item -ItemType Directory -Force "$env:TEMP\hd2arch").FullName
$lists=@{}; for($k=0;$k -lt $Jobs;$k++){ $lists[$k]=New-Object Collections.ArrayList }
$i=0; foreach($n in $want){ [void]$lists[$i % $Jobs].Add($n); $i++ }
$ps=@()
for($k=0;$k -lt $Jobs;$k++){
  if($lists[$k].Count){
    $p=Start-Process $Blender -ArgumentList '-b','--factory-startup','--python',"`"$PSScriptRoot\hd2_arch.py`"",'--',"`"$Out`"","`"$Font`"",($lists[$k] -join ',') -PassThru -WindowStyle Hidden -RedirectStandardOutput "$log\$k.txt" -RedirectStandardError "$log\$k.err"
    $null=$p.Handle; try{$p.PriorityClass='BelowNormal'}catch{}; $ps+=$p
  }
}
$ps | ForEach-Object { $_.WaitForExit() }
for($k=0;$k -lt $Jobs;$k++){ if(Test-Path "$log\$k.txt"){ Get-Content "$log\$k.txt" | Select-String '^ARCH' | ForEach-Object Line; Get-Content "$log\$k.err" | Select-String 'File|Error' | Select-Object -Last 4 | ForEach-Object Line; Remove-Item "$log\$k.txt","$log\$k.err" } }
($all | Where-Object { Test-Path "$Out\$_.bytes" }) -join "`n" | Out-File "$Out\index.txt" -Encoding ascii
