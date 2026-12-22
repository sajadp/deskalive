# Supply two already reviewed, clean source snapshots. Nothing is activated.
param(
    [Parameter(Mandatory=$true)][string]$Baseline,
    [Parameter(Mandatory=$true)][string]$OriginalPR,
    [ValidateRange(3000,60000)][int]$Milliseconds=8000,
    [ValidateRange(1,10)][int]$Repeats=2
)
$ErrorActionPreference='Stop'
$paths=@{base=(Resolve-Path $Baseline).Path; pr=(Resolve-Path $OriginalPR).Path; revised=$PSScriptRoot}
$work=New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot ('test-bench-'+[guid]::NewGuid().ToString('N')))
$csv=Join-Path $work.FullName 'performance.csv'
'version,layout,run,phase,seconds,cpu_percent,mean_ws_mib,peak_ws_mib,mean_private_mib,updates,samples,processors' | Set-Content $csv -Encoding ASCII
Write-Output $csv
$compiler=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
foreach($variant in @('base','pr','revised')){
    $source=$paths[$variant]
    $out=New-Item -ItemType Directory -Path (Join-Path $work.FullName $variant)
    $names=@('GlowLagoon.cs','Ui.cs','Startup.cs','Updates.cs','Shell.cs','Scene.cs','Coast.cs','Habitat.cs','Studio.cs','Worlds.cs','Gaze.cs','Polar.cs','Glass.cs','Garden.cs')
    if($variant -ne 'base'){$names+='Displays.cs'}
    if($variant -eq 'revised'){$names+=@('DisplaySettings.cs','Usage.cs','Adaptive.cs','Climate.cs','Living.cs','Atmosphere.cs','Snow.cs','Kitten.cs','Carpet.cs','Aurora.cs','Inspector.cs','SnowWindows.cs','Symbols.cs','RugWindow.cs')}
    foreach($name in $names){
        $text=[IO.File]::ReadAllText((Join-Path $source $name))
        $text=$text.Replace('Environment.GetFolderPath(Environment.SpecialFolder.Startup)','Environment.CurrentDirectory').Replace('Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)','Environment.CurrentDirectory')
        if($name -eq 'GlowLagoon.cs'){
            if(!$text.Contains('Point mouse=Cursor.Position;')){throw 'Unknown tick implementation'}
            $text=$text.Replace('Point mouse=Cursor.Position;', 'Point mouse=benchmarkPointer;')
        }
        [IO.File]::WriteAllText((Join-Path $out.FullName $name),$text,[Text.Encoding]::UTF8)
    }
    $symbol=@{base='BASELINE';pr='ORIGINAL_PR';revised='REVISED'}[$variant]
    Push-Location $out.FullName
    try{
        # Use the same embedded preview catalog in all three instrumented processes.
        & $compiler /nologo /unsafe /platform:x64 /optimize+ "/define:$symbol" /main:DisplayBench /out:Bench.exe "/win32manifest:$source\app.manifest" "/resource:$PSScriptRoot\catalog.png,catalog" "/resource:$PSScriptRoot\models\snow.png,snow" "/resource:$PSScriptRoot\models\kitten.png,kitten" "/resource:$PSScriptRoot\models\loft.png,loft" /r:System.Net.Http.dll /r:System.Web.Extensions.dll "$PSScriptRoot\DisplayBench.cs" @names
        if($LASTEXITCODE){throw "Compile failed for $variant"}
    }finally{Pop-Location}
}
$runs=@('base single','revised single','pr independent','revised independent','pr span','revised span')
for($repeat=1;$repeat -le $Repeats;$repeat++){
    foreach($run in $runs){
        $variant,$layout=$run.Split(' ')
        Push-Location (Join-Path $work.FullName $variant)
        try{
            & .\Bench.exe $variant $layout $Milliseconds $repeat $csv
            if($LASTEXITCODE){throw "Measurement failed for $run"}
        }finally{Pop-Location}
    }
    [array]::Reverse($runs)
}
