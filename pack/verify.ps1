param([string]$Compiler,[string]$Payload,[string]$Stage)
$ErrorActionPreference="Stop"
$test="$Stage\fixture"
& $Compiler --quiet "--define=Payload=$Payload" "--define=Smoke=$test" "--output-dir=$Stage" "--output-filename=InstallerCheck" "$PSScriptRoot/SkillHub.iss"
if($LASTEXITCODE){throw "Smoke installer compilation failed"}
$p=Start-Process -FilePath "$Stage/InstallerCheck.exe" -ArgumentList '/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART',("/LOG=`""+$Stage+"\install.log`"") -WindowStyle Hidden -Wait -PassThru
if($p.ExitCode -ne 0){throw "Inno installer test failed ($($p.ExitCode))"}
foreach($file in 'SkillHub.exe','SkillHub.dll','Markdig.Signed.dll','lib/Markdig-LICENSE.txt','lib/FluentWpfCore-LICENSE.txt','runtime/host/fxr/10.0.13/hostfxr.dll','runtime/shared/Microsoft.WindowsDesktop.App/10.0.13/PresentationFramework.dll','runtime/shared/Microsoft.NETCore.App/10.0.13/coreclr.dll'){
 if(!(Test-Path (Join-Path $test $file))){throw $file}
}
$env:DOTNET_HOST_TRACE='1'
$env:DOTNET_HOST_TRACEFILE=Join-Path $test 'host.log'
$check=Start-Process -FilePath (Join-Path $test 'SkillHub.exe') -ArgumentList '--verify' -WindowStyle Hidden -PassThru
if(!$check.WaitForExit(25000) -or $check.ExitCode -ne 0){throw "AppHost failed"}
if(!(Select-String -Path $env:DOTNET_HOST_TRACEFILE -SimpleMatch 'runtime\shared\Microsoft.WindowsDesktop.App\10.0.13' -Quiet)){throw "Runtime isolation not verified"}
"PASS extraction + private runtime + WPF startup"
$test

foreach($file in 'SkillHub.exe','SkillHub.dll','Markdig.Signed.dll'){
 if((Get-FileHash "$Payload/$file").Hash -ne (Get-FileHash "$test/$file").Hash){throw "Payload mismatch"}
}
"PASS Inno Setup test payload"


