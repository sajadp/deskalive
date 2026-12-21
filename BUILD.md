# Building DeskAlive 0.3.1

Extract the source to a writable folder on Windows x64 with .NET Framework 4.8. Open PowerShell there and run

    .\build.ps1 -Test

This compiles the gallery renderer, generates the thumbnail catalog, runs the lagoon and scene regression tests, regenerates the icon and builds DeskAlive.exe. For the standard offline build, run .\build.ps1 using the included icon. The local C# compiler uses /unsafe for bounded bitmap reads, compositing and scaling. The offline build needs no npm install.

## Optional developer checks

Use a test account. Build the application first. Compile Acceptance.cs as a separate x64 executable beside the product to exercise its gallery.

    $c = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    & $c /nologo /target:exe /platform:x64 /win32manifest:app.manifest Acceptance.cs
    .\Acceptance.exe

The default test saves local screenshots of the app using synthetic imagery. Passing --live explicitly activates a temporary desktop layer, switches themes and removes the layer. Do this only on a test desktop with other copies closed and sign-in disabled.

The startup and version parsing test uses its own temporary directory. Add the argument web only for a public request to the release endpoint.

    . .\build.ps1
    & $compiler /nologo /unsafe /platform:x64 /main:OptionsTest /r:System.Net.Http.dll /r:System.Web.Extensions.dll OptionsTest.cs @scene Shell.cs GlowLagoon.cs Ui.cs Startup.cs Updates.cs
    .\OptionsTest.exe

Dot-sourcing the script exposes the same compiler, sources and resources for developer binaries.

    & $compiler /nologo /unsafe /platform:x64 /optimize+ /out:BenchFinal.exe BenchFinal.cs @scene @assets
    .\BenchFinal.exe
    & $compiler /nologo /unsafe /platform:x64 /optimize+ /out:Preview.exe Preview.cs @scene @assets
    .\Preview.exe

The benchmark uses a scripted pointer. Preview needs FFmpeg with libx264 on PATH, writes a silent local MP4, and generates PNGs. Both operate offscreen.

## Regenerating the poses

Optional, only when changing the models. The source ships with precomputed pose packs. Use Node 22, Edge, and an npm cache or network access for dependency installation.

    Set-Location models
    npm ci --ignore-scripts
    node render.mjs all
    Set-Location ..
    .\build.ps1 -Test

The generator serves local geometry over loopback. Three.js 0.187.0 and playwright-core 1.66.1 are build-time dependencies. See models for their notices. The packs are length-prefixed JPEGs. Each person has a full background and a 31 × 19 grid of cropped views. Snow Puff has one body pose. Gaze.cs draws the tracked facial features at runtime.

## Files

Scene.cs dispatches scene changes. Coast.cs and Habitat.cs draw terrain and ocean layers. Polar.cs, Garden.cs, Glass.cs and Gaze.cs implement the scene interactions. Shell.cs isolates the Windows Explorer integration. GlowLagoon.cs retains the original internal class name and implements the DeskAlive lifecycle. Ui.cs, Startup.cs and Updates.cs implement the gallery, opt-in sign-in and the manual release check.

The repository and author link live in Updates.cs. Publish stable versions as vMAJOR.MINOR.PATCH when ready. Update Releases.VersionText and app.manifest together. The assembly, settings, version check and HTTP user agent use VersionText.
