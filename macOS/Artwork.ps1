# Build the Apple resources from our original Windows drawing code. No desktop access.
param([string]$Output = 'mac-art')
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)
$dest = (New-Item -ItemType Directory -Force $Output).FullName
$compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sources = 'Scene Visitors Gulf Coast Habitat Studio Worlds Gaze Polar Glass Garden Living Atmosphere Snow Kitten Carpet Aurora'.Split(' ') | ForEach-Object { "$_.cs" }
$assets = @('/resource:models\10.bin,m10','/resource:models\13.bin,m13','/resource:models\14.bin,m14','/resource:models\15.bin,m15','/resource:models\17.bin,m17','/resource:models\20.bin,m20','/resource:models\snow.png,snow','/resource:models\kitten.png,kitten','/resource:models\loft.png,loft')
$exe = Join-Path $env:TEMP ("DeskAlive-Art-" + [guid]::NewGuid().ToString('N') + ".exe")
try {
  & $compiler /unsafe /nologo /target:exe /platform:x64 /optimize+ "/out:$exe" macOS\Artwork.cs @sources @assets
  if ($LASTEXITCODE) { throw 'Could not compile resource generator' }
  & $exe $dest
  if ($LASTEXITCODE) { throw 'Resource validation failed' }
} finally {
  if (Test-Path -LiteralPath $exe) { Remove-Item -LiteralPath $exe }
}
