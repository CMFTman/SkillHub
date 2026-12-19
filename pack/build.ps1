$ErrorActionPreference="Stop"
Set-Location "$PSScriptRoot/.."
$dotnet="$env:ProgramFiles/dotnet"
$iscc=@("$env:ProgramFiles\Inno Setup 7\ISCC.exe","$env:LOCALAPPDATA\Programs\Inno Setup 7\ISCC.exe",(Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source)|Where-Object {$_ -and (Test-Path $_)}|Select-Object -First 1
if(!$iscc){throw "Inno Setup 7 compiler missing"}
$ver="10.0.13"
$base=(Resolve-Path ..).Path
$out=Join-Path $base "build-$([guid]::NewGuid().ToString('N'))"
$app="$out/app"
$dest=Join-Path $base '../outputs'
New-Item -ItemType Directory -Force $dest,$app|Out-Null
dotnet restore SkillHub.csproj --source $base -p:NuGetAudit=false
dotnet publish SkillHub.csproj --no-restore -c Release -p:AppHostDotNetSearch=AppRelative -p:AppHostRelativeDotNet=runtime -p:UseSharedCompilation=false -o $app
if($LASTEXITCODE){throw "Build failed"}
foreach($dir in 'host/fxr','shared/Microsoft.NETCore.App','shared/Microsoft.WindowsDesktop.App'){
 New-Item -ItemType Directory -Force "$app/runtime/$dir"|Out-Null
 Copy-Item "$dotnet/$dir/$ver" "$app/runtime/$dir" -Recurse
}
Copy-Item "$dotnet/*.txt" "$app/runtime"

if(!(Test-Path "$app/Markdig.Signed.dll")){throw "Missing Markdig"}
if(!(Test-Path "$app/lib/Markdig-LICENSE.txt")){throw "Missing Markdig license"}
& $iscc --quiet "--define=Payload=$app" "--output-dir=$out" "$PSScriptRoot/SkillHub.iss"
if($LASTEXITCODE){throw "Installer build failed"}
& "$PSScriptRoot/verify.ps1" -Compiler $iscc -Payload $app -Stage $out
Copy-Item "$out/SkillHub-Setup.exe" "$dest/SkillHub-Setup.exe" -Force
Get-FileHash "$dest/SkillHub-Setup.exe" | Select-Object -ExpandProperty Hash
