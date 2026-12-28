param([switch]$Test)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$compiler=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path $compiler)){throw 'Missing Windows .NET Framework x64 compiler'}
$assets=@('/resource:models\10.bin,m10','/resource:models\13.bin,m13','/resource:models\14.bin,m14','/resource:models\15.bin,m15','/resource:models\17.bin,m17','/resource:models\20.bin,m20','/resource:models\snow.png,snow','/resource:models\kitten.png,kitten','/resource:models\loft.png,loft')
$scene=@('Scene.cs','Visitors.cs','Gulf.cs','Coast.cs','Habitat.cs','Studio.cs','Worlds.cs','Gaze.cs','Polar.cs','Glass.cs','Garden.cs','Living.cs','Atmosphere.cs','Snow.cs','Kitten.cs','Carpet.cs','Aurora.cs')
$runtime=@('GlowLagoon.cs','Workshop.cs','Controls.cs','Companion.cs','LedgeCat.cs','Profiles.cs','Share.cs','Gallery.cs','Ui.cs','Startup.cs','Updates.cs','Usage.cs','Shell.cs','SkyPresenter.cs','Displays.cs','DisplaySettings.cs','Adaptive.cs','AudioMeter.cs','Climate.cs','Inspector.cs','SnowWindows.cs','Symbols.cs','RugWindow.cs','PortraitDrag.cs')
$runtime+=@('CursorArt.cs','CursorMotion.cs','CursorWindow.cs','CursorPicker.cs','PetRig.cs')
$appFlags=@('/unsafe','/nologo','/platform:x64','/optimize+','/win32manifest:app.manifest','/r:System.Net.Http.dll','/r:System.Web.Extensions.dll','/resource:catalog.png,catalog','/resource:models\Vaz400.ttf,regular','/resource:models\Vaz700.ttf,bold','/resource:models\Vazirmatn-OFL.txt,ofl','/resource:community\public.txt,gallery-key','/resource:community\approved.dag,gallery')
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
    foreach($suite in @('OptionsTest','DisplayTest','WorldTests','RevisionTests','MotionTests','StudioTests','SnowTests','CursorTests')){
        $source=if($suite -eq 'DisplayTest'){'DisplaysTest.cs'}else{"$suite.cs"}
        & $compiler @appFlags /target:exe "/main:$suite" "/out:$suite.exe" $source @runtime @scene @assets
        if($LASTEXITCODE){throw "Could not compile $suite"}
        & ".\$suite.exe"
        if($LASTEXITCODE){throw "$suite failed"}
    }
}
& $compiler @appFlags /target:winexe /win32icon:lagoon.ico /out:DeskAlive.exe @runtime @scene @assets
if($LASTEXITCODE){throw 'Build failed'}
Get-Item .\DeskAlive.exe | Select-Object Name,Length
