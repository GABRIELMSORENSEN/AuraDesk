$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$sdk=$env:ANDROID_HOME
if(!$sdk){$sdk="$env:LOCALAPPDATA\Android\Sdk"}
$tools="$sdk\build-tools\35.0.0"
$api="$sdk\platforms\android-35\android.jar"
$out=Join-Path $env:TEMP ("aura-android-"+[guid]::NewGuid())
New-Item -ItemType Directory "$out\classes","$out\dex" -Force | Out-Null
function Invoke-BuildStep([string]$program,[string[]]$arguments){
 & $program @arguments
 if($LASTEXITCODE -ne 0){throw "Falha ao executar $program"}
}
Invoke-BuildStep "$tools\aapt2.exe" @('compile','--dir','res','-o',"$out\res.zip")
Invoke-BuildStep "$tools\aapt2.exe" @('link','-o',"$out\base.apk",'-I',$api,'--manifest','AndroidManifest.xml','-A','assets',"$out\res.zip")
Invoke-BuildStep javac @('-encoding','UTF-8','--release','8','-classpath',$api,'-d',"$out\classes",'Main.java','AuraWallpaper.java','Downloads.java','Clip.java','VideoCanvas.java','Drag.java','Widgets.java','RainClocks.java','ColorWheel.java')
Invoke-BuildStep jar @('cf',"$out\classes.jar",'-C',"$out\classes",'.')
Invoke-BuildStep "$tools\d8.bat" @('--lib',$api,'--min-api','26','--output',"$out\dex","$out\classes.jar")
Invoke-BuildStep jar @('uf',"$out\base.apk",'-C',"$out\dex",'classes.dex')
Invoke-BuildStep "$tools\zipalign.exe" @('-f','4',"$out\base.apk","$out\aligned.apk")
$keys="$env:USERPROFILE\.android\AuraDesk"
New-Item -ItemType Directory -Force $keys | Out-Null
$key="$keys\release.jks"
$pw="$keys\password.dpapi"
if(!(Test-Path $key)){
 $rnd=[Security.Cryptography.RandomNumberGenerator]::Create()
 $bytes=New-Object byte[] 36
 $rnd.GetBytes($bytes)
 $secret=ConvertTo-SecureString ([Convert]::ToBase64String($bytes)) -AsPlainText -Force
 ConvertFrom-SecureString $secret | Set-Content $pw
}
$secret=Get-Content $pw | ConvertTo-SecureString
try{
 $env:AURA_BUILD_PASS=[Net.NetworkCredential]::new('', $secret).Password
 if(!(Test-Path $key)){
 Invoke-BuildStep keytool @('-genkeypair','-alias','aura','-keyalg','RSA','-keysize','3072','-validity','10000','-dname','CN=Aura Desk','-keystore',$key,'-storepass:env','AURA_BUILD_PASS','-keypass:env','AURA_BUILD_PASS')
 }
 Invoke-BuildStep "$tools\apksigner.bat" @('sign','--ks',$key,'--ks-pass','env:AURA_BUILD_PASS','--key-pass','env:AURA_BUILD_PASS','--out',"$env:TEMP\AuraDesk-Android.apk","$out\aligned.apk")
}finally{Remove-Item Env:\AURA_BUILD_PASS -ErrorAction Ignore}
Invoke-BuildStep "$tools\apksigner.bat" @('verify','--verbose',"$env:TEMP\AuraDesk-Android.apk")
Get-FileHash "$env:TEMP\AuraDesk-Android.apk" | Format-List Hash,Path
