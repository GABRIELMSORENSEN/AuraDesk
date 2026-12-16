param([switch]$Live,[switch]$Taskbar)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$work=Join-Path $env:TEMP ('AuraE2E-'+[guid]::NewGuid())
New-Item -ItemType Directory -Path $work,"$work\SteamCMD" | Out-Null
Write-Output $work
Copy-Item "$root\*.cs","$root\*.dll","$root\*.ico","$root\*.manifest","$PSScriptRoot\*.cs" $work
Push-Location $work
try {
 function SubstituteSource($file,$before,$after){
  $source=Get-Content $file -Encoding UTF8 -Raw
  if(!$source.Contains($before)){throw "Missing $before"}
  $source.Replace($before,$after) | Set-Content $file -Encoding UTF8
 }
 SubstituteSource Aura.cs 'static void Main(' 'static void ProductionMain('
 SubstituteSource Aura.cs 'Concat(SteamLibraries().Select' 'Concat(new string[0].Select'
 SubstituteSource Aura.cs 'Bar(pref.clear);' ''
 SubstituteSource Aura.cs 'RunAtLogin();' ''
 SubstituteSource Aura.cs 'catch(Exception e){MessageBox.Show(e.Message,"Aura Desk");}' 'catch{throw;}'
 $fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
 if($Live){
  SubstituteSource WorkshopDownloads.cs 'return Path.Combine(home,"SteamCMD");' 'return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AuraDesk","SteamCMD");'
 }
 if(!$Live -and !$Taskbar){
 SubstituteSource Options.cs 'new List<Listing>{Lookup(key)}' 'new List<Listing>{TestLookup(key)}'
 SubstituteSource WorkshopDownloads.cs 'Process.Start(new ProcessStartInfo("steam://url/CommunityFilePage/"+id){UseShellExecute=true});' 'requested=id;'
 foreach($file in 'WorkshopDownloads.cs','Workshop.cs'){SubstituteSource $file 'PublicOriginal(' 'TestDetails('}
 SubstituteSource Workshop.cs 'static PublicFile TestDetails(' 'static PublicFile PublicOriginal('
 SubstituteSource Workshop.cs 'Path.Combine(Environment.SystemDirectory,"curl.exe")' 'Path.Combine(home,"Fixture.exe")'
 'fixture_user' | Set-Content SteamCMD\account.txt
 & "$fx\csc.exe" /nologo Fixture.cs
 Copy-Item Fixture.exe SteamCMD\steamcmd.exe
 ffmpeg.exe -loglevel error -f lavfi -i testsrc2=size=160x90:rate=10 -t 2 -c:v libx264 clip.mp4
 ffmpeg.exe -loglevel error -i clip.mp4 clip.gif
 }
 $line=(Get-Content "$root\build.ps1" | Where-Object {$_ -like '*csc.exe*'}).Replace('/out:$Output','/out:Test.exe')+' WorkshopE2E.cs'
 Set-Content compile.ps1 $line
 .\compile.ps1
 if($LASTEXITCODE){throw 'Compile failed'}
 $mode=if($Taskbar){"/taskbar"}elseif($Live){"/live"}else{"/offline"}
 $process=Start-Process -ArgumentList $mode -FilePath "$work\Test.exe" -WorkingDirectory $work -WindowStyle Hidden -PassThru
 if(!$process.WaitForExit($(if($Live){270000}else{60000}))){$process.Kill();throw 'E2E timeout'}
 Get-Content results.txt -Encoding UTF8
 if($process.ExitCode -ne 0 -or !(Select-String -Path results.txt -SimpleMatch 'PASS all')){throw 'E2E failed'}
} finally {Pop-Location}
