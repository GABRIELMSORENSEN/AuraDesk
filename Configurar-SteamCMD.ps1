# Configuração opcional para Windows. O AuraDesk não executa este script durante os downloads.
param([string]$Conta,[switch]$Login)
$ErrorActionPreference='Stop'
$dir=Join-Path $env:LOCALAPPDATA 'AuraDesk\SteamCMD'
$exe=Join-Path $dir 'steamcmd.exe'
$config=Join-Path $dir 'account.txt'
if(!$Conta -and (Test-Path -LiteralPath $config)){$Conta=(Get-Content -LiteralPath $config -Raw).Trim()}
if(!$Conta){$Conta=(Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).AutoLoginUser}
if($Conta -notmatch '^[a-zA-Z0-9_]{2,64}$' -or $Conta -eq 'anonymous'){throw 'Informe o nome de login com -Conta. Não informe senha.'}
function Confirm-ValvePublisher([string]$Path){
 $signature=Get-AuthenticodeSignature -LiteralPath $Path
 if($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch '(^|, )O=Valve( Corp\.)?(,|$)'){throw 'Assinatura da Valve não confirmada.'}
}
New-Item -ItemType Directory -Force -Path $dir | Out-Null
if(!(Test-Path -LiteralPath $exe)){
 $temp=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ('AuraValve-'+[guid]::NewGuid()))
 $zip=Join-Path $temp.FullName 'steamcmd.zip'
 Invoke-WebRequest -UseBasicParsing -Uri 'https://steamcdn-a.akamaihd.net/client/installer/steamcmd.zip' -OutFile $zip
 Expand-Archive -LiteralPath $zip -DestinationPath $temp.FullName
 $bootstrap=Join-Path $temp.FullName 'steamcmd.exe'
 Confirm-ValvePublisher $bootstrap
 [IO.File]::Copy($bootstrap,$exe,$false)
}
Confirm-ValvePublisher $exe
if(!(Test-Path -LiteralPath "$dir\steamclient.dll")){
 $p=Start-Process -FilePath $exe -WorkingDirectory $dir -ArgumentList '+quit' -WindowStyle Hidden -Wait -PassThru
 if(!(Test-Path -LiteralPath "$dir\steamclient.dll")){throw 'A atualização inicial não terminou. Verifique a conexão e tente novamente.'}
 Confirm-ValvePublisher $exe
}
Set-Content -LiteralPath $config -Encoding ASCII -Value $Conta
Write-Output 'SteamCMD configurado. O login inicial é separado da sessão do cliente Steam.'
if($Login){
 # O próprio cliente da Valve interage com o usuário. Nenhuma senha é passada ao script.
 Push-Location $dir
 try{& $exe '+login' $Conta '+quit'
 if($LASTEXITCODE){throw 'A Valve não confirmou o login. Verifique a mensagem do SteamCMD.'}
 }finally{Pop-Location}
}
