param([switch]$Test)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$compiler=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path $compiler)){throw 'Missing Windows .NET Framework x64 compiler'}
$assets=@('/resource:models\10.bin,m10','/resource:models\13.bin,m13','/resource:models\20.bin,m20')
$scene=@('Scene.cs','Coast.cs','Habitat.cs','Studio.cs','Worlds.cs','Gaze.cs','Polar.cs','Glass.cs','Garden.cs')
& $compiler /unsafe /nologo /target:exe /platform:x64 /optimize+ /out:Catalog.exe Catalog.cs @scene @assets
if($LASTEXITCODE){throw 'catalog build'}
& .\Catalog.exe
if($LASTEXITCODE){throw 'catalog render'}
if($Test){
    & $compiler /unsafe /nologo /target:exe /platform:x64 /optimize+ /out:SceneTests.exe Art.cs @scene @assets
    if($LASTEXITCODE){throw 'Could not build tests'}
    & .\SceneTests.exe
    if($LASTEXITCODE){throw 'Scene tests failed'}
    & $compiler /unsafe /nologo /target:exe /platform:x64 /optimize+ /out:Smoke.exe Smoke.cs @scene @assets
    if($LASTEXITCODE){throw 'Smoke build failed'}
    & .\Smoke.exe
    if($LASTEXITCODE){throw 'Smoke checks failed'}
}
& $compiler /unsafe /nologo /target:winexe /platform:x64 /optimize+ /win32manifest:app.manifest /win32icon:lagoon.ico /out:DeskAlive.exe GlowLagoon.cs Displays.cs Ui.cs Updates.cs Startup.cs /r:System.Net.Http.dll /r:System.Web.Extensions.dll /resource:catalog.png,catalog @scene @assets Shell.cs
if($LASTEXITCODE){throw 'Build failed'}
Get-Item .\DeskAlive.exe | Select-Object Name,Length
