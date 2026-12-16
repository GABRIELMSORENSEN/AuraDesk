param(
 [string]$Serial,
 [string]$VideoId,
 [switch]$AllVideos
)
$ErrorActionPreference='Stop'
$adb="$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
if(!(Test-Path $adb)){$adb=(Get-Command adb.exe).Source}
$phones=@(& $adb devices | Where-Object {$_ -match '\sdevice$'} | ForEach-Object {($_ -split '\s')[0]})
if(!$Serial){$phones=@($phones | Where-Object {(& $adb -s $_ shell getprop ro.build.characteristics) -notmatch 'vr' -and (& $adb -s $_ shell getprop ro.product.model) -notmatch 'Quest'}) 
 if($phones.Count -ne 1){throw 'Conecte somente um celular autorizado ou use -Serial.'}
 $Serial=$phones[0]
}
if($Serial -notin $phones){throw 'Celular indisponível no ADB.'}
if(!((& $adb -s $Serial shell pm path --user 0 com.gabrielmsorensen.auradesk) -match 'package:')){throw 'Instale o Aura Desk no celular primeiro.'}
$remote='/sdcard/Android/data/com.gabrielmsorensen.auradesk/files/Workshop'
& $adb -s $Serial shell test -d $remote
if($LASTEXITCODE){throw 'Abra o Aura Desk 1.1 no Android antes de enviar.'}
$dir=Join-Path $env:TEMP ('Aura-Workshop-'+[guid]::NewGuid())
New-Item -ItemType Directory -Path $dir | Out-Null
$steam=Get-ItemPropertyValue HKCU:\Software\Valve\Steam SteamPath
$paths=@($steam)
foreach($line in (Get-Content "$steam\steamapps\libraryfolders.vdf" -Encoding UTF8)){
 if($line -match '"path"\s+"([^"]+)"'){$paths+=$Matches[1].Replace('\\','\')}
}
$records=@{}
$videos=@{}
foreach($root in $paths){
 $work=Join-Path $root 'steamapps\workshop\content\431960'
 if(!(Test-Path $work)){continue}
 foreach($sub in (Get-ChildItem -LiteralPath $work -Directory)){
 $id=$sub.Name
 if($id -notmatch '^\d+$' -or $records.ContainsKey($id) -or ($sub.Attributes -band [IO.FileAttributes]::ReparsePoint)){continue}
 $meta=Join-Path $sub.FullName 'project.json'
 if(!(Test-Path -LiteralPath $meta)){continue}
 try{$item=Get-Content -Raw -LiteralPath $meta -Encoding UTF8 | ConvertFrom-Json}catch{continue}
 $cover=''
 foreach($prop in 'preview','file'){
 $leaf=[string]$item.$prop
 if(!$leaf -or $leaf -ne [IO.Path]::GetFileName($leaf)){continue}
 $path=Join-Path $sub.FullName $leaf
 if(!(Test-Path -LiteralPath $path -PathType Leaf) -or ((Get-Item -LiteralPath $path).Attributes -band [IO.FileAttributes]::ReparsePoint)){continue}
 if($prop -eq 'preview' -and $leaf -match '\.(jpg|png|jpeg|gif)$'){
 $cover=$id+[IO.Path]::GetExtension($path)
 Copy-Item -LiteralPath $path -Destination "$dir\$cover"
 }
 if($prop -eq 'file' -and $item.type -eq 'video' -and $leaf -match '\.mp4$'){$videos[$id]=$path}
 }
 $records[$id]=[ordered]@{id=$id;title=[string]$item.title;kind=[string]$item.type;cover=$cover}
 }}
if(!$records.Count){throw 'Nenhum projeto local da Oficina encontrado.'}
[IO.File]::WriteAllText("$dir\index.json",(ConvertTo-Json -InputObject @($records.Values | Sort-Object title) -Compress),[Text.UTF8Encoding]::new($false))
$catalog="$dir\index.json"
Move-Item -LiteralPath $catalog -Destination "$dir\index.part"
& $adb -s $Serial push --sync "$dir\." "$remote/"
if($LASTEXITCODE){throw 'Falha ao copiar o catálogo.'}
& $adb -s $Serial shell mv "$remote/index.part" "$remote/index.json"
if($LASTEXITCODE){throw 'Falha ao salvar o catálogo.'}
Write-Output "$($records.Count) projetos, $($videos.Count) vídeos."
if($VideoId -and !$videos.ContainsKey($VideoId)){throw 'O vídeo não está instalado.'}
foreach($id in $videos.Keys){
 if(!$AllVideos -and $VideoId -ne $id){continue}
 $src=$videos[$id]
 & $adb -s $Serial push "$src" "$remote/$id.part"
 if($LASTEXITCODE){throw 'Falha no envio do vídeo.'}
 $localHash=(Get-FileHash -LiteralPath $src).Hash
 $phoneHash=(& $adb -s $Serial shell sha256sum "$remote/$id.part")
 if(!$phoneHash -or ($phoneHash -split '\s+')[0] -ne $localHash){throw 'O vídeo recebido não corresponde ao original.'}
 & $adb -s $Serial shell mv "$remote/$id.part" "$remote/$id.mp4"
 if($LASTEXITCODE){throw 'Falha ao salvar vídeo.'}
 $probe=Get-Command ffprobe.exe -ErrorAction Ignore
 $ff=Get-Command ffmpeg.exe -ErrorAction Ignore
 if($probe -and $ff){
 $dim=(& $probe.Source -v error -select_streams v:0 -show_entries stream=width,height -of csv=p=0 "$src") -split ','
 if($dim.Count -ge 2 -and [math]::Max([int]$dim[0],[int]$dim[1]) -gt 1920){
 $alt="$dir\$id.compat.mp4"
 & $ff.Source -nostdin -loglevel error -y -threads 3 -i "$src" -vf 'fps=30,scale=1920:1080:force_original_aspect_ratio=decrease:force_divisible_by=2' -c:v libx264 -threads 3 -preset veryfast -pix_fmt yuv420p -crf 19 -c:a aac -b:a 160k "$alt"
 if(!$LASTEXITCODE){
 & $adb -s $Serial push $alt "$remote/$id.compat.part"
 if(!$LASTEXITCODE){& $adb -s $Serial shell mv "$remote/$id.compat.part" "$remote/$id.compat.mp4"}
 }
 }
 }
}
if((Split-Path $dir -Parent) -eq $env:TEMP -and (Split-Path $dir -Leaf) -match '^Aura-Workshop-[0-9a-f-]{36}$'){Remove-Item -LiteralPath $dir -Recurse -Force}
