# From the candidate checkout: .\Measure-Snow.ps1 -Baseline ..\SnowBaseline
# Both trees must be trusted local Windows builds. Use a clean v0.8.1 for Baseline.
param([Parameter(Mandatory=$true)][string]$Baseline,
      [ValidateRange(3500,6000)][int]$Milliseconds=5000,
      [ValidateRange(1,5)][int]$Runs=2)
$ErrorActionPreference='Stop'
$trees=@((Resolve-Path -LiteralPath $Baseline).Path,$PSScriptRoot)
if($trees[0] -eq $trees[1]){throw 'Use separate build trees'}
$outDir=New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot ('test-snow-'+[guid]::NewGuid().ToString('N')))
$csv=Join-Path $outDir.FullName 'snow.csv'
'version,scenario,run,phase,seconds,cpu_percent,peak_ws_mib,peak_private_mib,frames,renders,flakes,processors' | Set-Content $csv -Encoding ASCII
Write-Output $csv
$probe=Join-Path $PSScriptRoot 'SnowTests.cs'
foreach($tree in $trees){
 Push-Location $tree
 try{
  . .\build.ps1
  & $compiler @appFlags /target:exe /main:SnowTests /out:SnowProbe.exe $probe @runtime @scene @assets
  if($LASTEXITCODE){throw 'Probe compile failed'}
  & .\SnowProbe.exe trace
  if($LASTEXITCODE){throw 'Trace failed'}
 }finally{Pop-Location}
}
foreach($scenario in @('balanced','focus','guard','eco')){
 for($i=1;$i -le $Runs;$i++){
  foreach($index in @(0,1)){
   $v=($i-1+$index)%2
   $name=@('baseline','candidate')[$v]
   $idle=if($scenario -eq 'balanced'){@(66,50)[$v]}else{90}
   $lines=& (Join-Path $trees[$v] 'SnowProbe.exe') measure $scenario $Milliseconds $idle
   if($LASTEXITCODE -or $lines.Count -ne 2){throw 'Probe failed'}
   foreach($line in $lines){
    $row="$name,$scenario,$i,$line"
    Add-Content $csv $row -Encoding ASCII
    Write-Output $row
   }
  }
 }
}
$rows=Import-Csv $csv
foreach($group in ($rows | Group-Object scenario,phase)){
 $a=@($group.Group | Where-Object version -eq baseline)
 $b=@($group.Group | Where-Object version -eq candidate)
 if($a.Count -ne $Runs -or $b.Count -ne $Runs){throw 'Incomplete comparison'}
 foreach($m in $b){
  $sleep=$m.scenario -eq 'eco' -and $m.phase -eq 'idle'
  if([int]$m.frames -lt 25 -or (([int]$m.flakes -eq 0) -ne $sleep) -or
     (([int]$m.renders -eq 0) -ne $sleep)){throw "Motion regression $($group.Name)"}
 }
 # Allow timer noise and the cost of replacing frozen frames. CPU is machine
 # normalized, so express the absolute allowance as 5% of ONE logical core.
 $base=($a | Measure-Object cpu_percent -Average).Average
 $current=($b | Measure-Object cpu_percent -Average).Average
 if($current -gt $base*1.25+5/[int]$b[0].processors){throw "CPU regression $($group.Name)"}
 foreach($key in @('peak_ws_mib','peak_private_mib')){
  if(($b | Measure-Object $key -Maximum).Maximum -gt 8+($a | Measure-Object $key -Maximum).Maximum){
   throw "Memory regression $($group.Name) $key"
  }
 }
}
Write-Output 'Snow CPU, memory and motion checks passed'
