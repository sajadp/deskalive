# Offscreen scene and scheduler comparison with synthetic input. No Shell, sound or network.
param([Parameter(Mandatory=$true)][string]$Baseline,[ValidateRange(3000,60000)][int]$Milliseconds=6000)
$ErrorActionPreference='Stop'
$source04=(Resolve-Path -LiteralPath $Baseline).Path
$work=New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot ('test-worlds-'+[guid]::NewGuid().ToString('N')))
$csv=Join-Path $work.FullName 'results.csv'
'version,layout,run,phase,seconds,cpu_percent,mean_ws_mib,peak_ws_mib,mean_private_mib,updates,samples,processors,theme,mode' | Set-Content $csv -Encoding ASCII
Write-Output $csv
$compiler=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
foreach($v in @('0.4.0','0.6.1')){
 $source=$source04
 $names=@('GlowLagoon.cs','Ui.cs','Startup.cs','Updates.cs','Usage.cs','Shell.cs','Displays.cs','DisplaySettings.cs','Scene.cs','Coast.cs','Habitat.cs','Studio.cs','Worlds.cs','Gaze.cs','Polar.cs','Glass.cs','Garden.cs')
 $defines='EVOLUTION'
 if($v -eq '0.6.1'){
  $source=$PSScriptRoot
  $names+=@('Living.cs','Atmosphere.cs','Snow.cs','Kitten.cs','Carpet.cs','Aurora.cs','Adaptive.cs','Climate.cs','Inspector.cs','SnowWindows.cs','Symbols.cs','RugWindow.cs')
  $defines='EVOLUTION;V5'
 }
 $dir=New-Item -ItemType Directory -Path (Join-Path $work.FullName $v)
 foreach($name in $names){
  $text=[IO.File]::ReadAllText((Join-Path $source $name))
  if($name -eq 'GlowLagoon.cs'){
   if(!$text.Contains('Point mouse=Cursor.Position;')){throw 'Missing tick input'}
   $text=$text.Replace('Point mouse=Cursor.Position;','Point mouse=benchmarkPointer;')
  }
  [IO.File]::WriteAllText((Join-Path $dir.FullName $name),$text,[Text.Encoding]::UTF8)
 }
 Push-Location $dir.FullName
 try{
  $models=@("/resource:$source\models\10.bin,m10","/resource:$source\models\13.bin,m13","/resource:$source\models\20.bin,m20")
  & $compiler /nologo /unsafe /platform:x64 /optimize+ "/define:$defines" /main:DisplayBench /out:Bench.exe "/win32manifest:$source\app.manifest" "/resource:$PSScriptRoot\catalog.png,catalog" "/resource:$PSScriptRoot\models\snow.png,snow" "/resource:$PSScriptRoot\models\kitten.png,kitten" "/resource:$PSScriptRoot\models\loft.png,loft" /r:System.Net.Http.dll /r:System.Web.Extensions.dll "$PSScriptRoot\DisplayBench.cs" @names @models
  if($LASTEXITCODE){throw 'Benchmark compile failed'}
 }finally{Pop-Location}
}
foreach($spec in @('0.6.1 22 snow','0.6.1 22 eco','0.6.1 23 kitten','0.6.1 23 eco','0.6.1 21 clear','0.4.0 21 clear')){
 $v,$theme,$mode=$spec.Split(' ')
 Push-Location (Join-Path $work.FullName $v)
 try{
  & .\Bench.exe $v single $Milliseconds 1 $csv $theme $mode
  if($LASTEXITCODE){throw 'Benchmark run failed'}
 }finally{Pop-Location}
}
