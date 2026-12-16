param([string]$Serial,[switch]$Refresh)
$ErrorActionPreference='Stop'
$adb="$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
if(!(Test-Path $adb)){$adb=(Get-Command adb.exe).Source}
$ff=(Get-Command ffmpeg.exe).Source
if(!$Serial){
 $phones=@(& $adb devices | Where-Object {$_ -match '\sdevice$'} | ForEach-Object {($_ -split '\s')[0]} | Where-Object {(& $adb -s $_ shell getprop ro.product.model) -notmatch 'Quest'})
 if($phones.Count -ne 1){throw 'Conecte somente um celular autorizado ou use -Serial.'}
 $Serial=$phones[0]
}
$remote='/sdcard/Android/data/com.gabrielmsorensen.auradesk/files/Workshop'
& $adb -s $Serial shell test -f "$remote/index.json"
if($LASTEXITCODE){throw 'Envie o catálogo primeiro.'}
$present=@(& $adb -s $Serial shell "ls $remote" | ForEach-Object {$_.Trim()})
$steam=Get-ItemPropertyValue HKCU:\Software\Valve\Steam SteamPath
$paths=@($steam)
foreach($line in (Get-Content "$steam\steamapps\libraryfolders.vdf" -Encoding UTF8)){
 if($line -match '"path"\s+"([^"]+)"'){$paths+=$Matches[1].Replace('\\','\')}
}
$count=0
$cache=Join-Path $env:LOCALAPPDATA 'AuraDesk\Previews'
New-Item -ItemType Directory -Path $cache -Force | Out-Null
$seen=@{}
foreach($root in ($paths|Select-Object -Unique)){
 $work=Join-Path $root 'steamapps\workshop\content\431960'
 if(!(Test-Path $work)){continue}
 foreach($sub in (Get-ChildItem -LiteralPath $work -Directory)){
 $id=$sub.Name
 if($seen.ContainsKey($id)){continue}
 $seen[$id]=$true
 if($id -notmatch '^\d+$' -or ($sub.Attributes -band [IO.FileAttributes]::ReparsePoint) -or "$id.mp4" -in $present -or (!$Refresh -and "$id.preview.mp4" -in $present)){continue}
 try{$item=Get-Content -Raw -LiteralPath "$($sub.FullName)\project.json" -Encoding UTF8 | ConvertFrom-Json}catch{continue}
 if($item.type -ne 'video' -or !$item.file -or $item.file -ne [IO.Path]::GetFileName($item.file)){continue}
 $src=Join-Path $sub.FullName $item.file
 if(!(Test-Path -LiteralPath $src -PathType Leaf) -or $src -notmatch '\.mp4$' -or ((Get-Item -LiteralPath $src).Attributes -band [IO.FileAttributes]::ReparsePoint)){continue}
 $out="$cache\$id.preview.mp4"
 if($Refresh -or !(Test-Path $out) -or (Get-Item $out).LastWriteTimeUtc -lt (Get-Item -LiteralPath $src).LastWriteTimeUtc){
 & $ff -nostdin -loglevel error -y -threads 3 -ss 0.5 -i $src -t 4 -c:a aac -b:a 96k -vf 'fps=15,scale=640:360:force_original_aspect_ratio=decrease:force_divisible_by=2' -c:v libx264 -threads 2 -preset veryfast -pix_fmt yuv420p -crf 24 "$cache\$id.work.mp4"
 if($LASTEXITCODE -or (Get-Item "$cache\$id.work.mp4").Length -lt 1000){continue}
 Move-Item -LiteralPath "$cache\$id.work.mp4" -Destination $out -Force
 }
 & $adb -s $Serial push $out "$remote/$id.preview.part" | Out-Null
 if($LASTEXITCODE){throw 'Falha no envio.'}
 & $adb -s $Serial shell mv "$remote/$id.preview.part" "$remote/$id.preview.mp4"
 if($LASTEXITCODE){throw 'Falha ao salvar prévia.'}
 $count++
 $present+="$id.preview.mp4"
 }}
Write-Output "$count prévias enviadas."
