param([string]$Output='AuraDesk.exe')
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$dest=Join-Path $env:TEMP 'AuraDeps'
New-Item -ItemType Directory -Path $dest -Force | Out-Null
function Install-AuraReference($name,$version,$hash){
 $archive="$dest\$name.zip"
 if(!(Test-Path $archive)){Invoke-WebRequest -UseBasicParsing "https://api.nuget.org/v3-flatcontainer/$name/$version/$name.$version.nupkg" -OutFile $archive}
 if((Get-FileHash $archive).Hash -ne $hash){throw "Hash invÃ¡lido para $name"}
 Expand-Archive $archive "$dest\$name" -Force
}
Install-AuraReference 'naudio' '1.10.0' 'E4A80EED41DAD794695F9C114432DE4667D20BDFA80825AA94D159708CF29217'
Install-AuraReference 'microsoft.web.webview2' '1.0.4370.26' '1C0DACAC84B70109B3FD42F90C53A0BA942ABC3A87590D7A4E0CCD86E4A06CF4'
$wv="$dest\microsoft.web.webview2"
Copy-Item "$dest\naudio\lib\net35\NAudio.dll","$wv\lib\net462\Microsoft.Web.WebView2.Core.dll","$wv\lib\net462\Microsoft.Web.WebView2.Wpf.dll","$wv\runtimes\win-x64\native\WebView2Loader.dll" . -Force
Copy-Item "$wv\LICENSE.txt" WebView2-LICENSE.txt -Force
Copy-Item "$wv\NOTICE.txt" WebView2-NOTICE.txt -Force
$fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /win32icon:AuraDesk.ico /win32manifest:aura.manifest /target:winexe /platform:x64 /optimize+ /out:$Output /r:Microsoft.Web.WebView2.Core.dll /r:Microsoft.Web.WebView2.Wpf.dll /r:NAudio.dll /r:"$fx\WPF\PresentationFramework.dll" /r:"$fx\WPF\PresentationCore.dll" /r:"$fx\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll Aura.cs Options.cs Studio.cs Wheel.cs Workshop.cs WorkshopDownloads.cs WorkshopImport.cs ScenePackage.cs
if($LASTEXITCODE){throw 'Falha na compilaÃ§Ã£o'}
