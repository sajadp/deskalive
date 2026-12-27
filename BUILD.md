# Building DeskAlive 0.9.1

Extract the source to a writable folder on Windows x64 with .NET Framework 4.8. Open PowerShell there and run

    .\build.ps1 -Test

This compiles the thumbnail renderer, generates the thumbnail catalog, runs the lagoon, scene, startup and display regression tests, regenerates the icon and builds DeskAlive.exe. For the standard offline build, run .\build.ps1 using the included icon. The local C# compiler uses /unsafe for bounded bitmap reads, compositing and scaling. The offline build needs no npm install.

WorldTests.cs covers the folded outline, overhang hit tests, sizing and saved profiles, aurora wake and rest, the snow model, wind, window motion, plowing, kitten gestures and rest, the settings panel, power controls and local preferences. It also exercises legacy preset and climate helpers. RevisionTests.cs adds panoramic rendering, light response, time, display profiles, icon refresh and per-display controls. Adaptive.cs reads local endpoint levels only for Northern Lights. The build embeds the snow village, kitten atlas and room under models. Keep these files with the source. Measure-Worlds.ps1 takes a local path to the v0.4.0 source as -Baseline and runs a separate process for each simulated scenario.

DisplaysTest.cs uses a temporary profile and synthetic display snapshots. It also probes the attached screens with invisible windows in the PerMonitorV2 process. No layer attaches to Explorer in these checks. The test entry point is DisplayTest. The normal build skips all tests.

## Optional developer checks

Use a test account. Build the application first. Compile Acceptance.cs as a separate x64 executable beside the product to exercise the eleven built-in wallpaper controls.

    $c = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    & $c /nologo /target:exe /platform:x64 /win32manifest:app.manifest Acceptance.cs
    .\Acceptance.exe

The default test uses a temporary profile, creates synthetic imagery and removes its temporary files on exit. Passing --live explicitly activates a temporary desktop layer, switches themes and removes the layer. Do this only on a test desktop with other copies closed and sign-in disabled.

The startup and version parsing test uses its own temporary directory. Add the argument web only for a public request to the release endpoint.

    . .\build.ps1 -Test
    .\OptionsTest.exe

Dot-sourcing the script exposes the same compiler, sources and resources for developer binaries.

    & $compiler @appFlags /main:EdgeProbe /out:EdgeProbe.exe EdgeProbe.cs @runtime @scene @assets
    .\EdgeProbe.exe

EdgeProbe moves one transparent test window outside the virtual desktop and checks the native window frame, snow loss and particle spill. It does not verify live Explorer compositing. On success it prints both positions and a spill rectangle and exits with code 0.

    & $compiler /nologo /unsafe /platform:x64 /optimize+ /out:BenchFinal.exe BenchFinal.cs @scene @assets
    .\BenchFinal.exe
    & $compiler /nologo /unsafe /platform:x64 /optimize+ /out:Preview.exe Preview.cs @scene @assets
    .\Preview.exe

The benchmark uses a scripted pointer. Preview needs FFmpeg with libx264 on PATH, writes a silent local MP4, and generates PNGs. Both operate offscreen.

For dual-display comparisons see [the measurements and reproduction steps](PERFORMANCE.md). The older BenchFinal harness above uses different workloads. Displays.cs contains the physical coordinate mapping and allocation guard. DisplaySettings.cs contains the local display profiles and role selection.

## Regenerating the poses

Optional, only when changing the models. The source ships with precomputed pose packs. Use Node 22, Edge, and an npm cache or network access for dependency installation.

    Set-Location models
    npm ci --ignore-scripts
    node render.mjs all
    Set-Location ..
    .\build.ps1 -Test

The generator serves local geometry over loopback. Three.js 0.187.0 and playwright-core 1.66.1 are build-time dependencies. See models for their notices. The packs contain length-prefixed images. Each person has a full background and a 31 × 19 grid of cropped views. The original selection ID 13 now loads the bear. The other Desk Pals packs are 14, 15 and 17. All four contain a background and separately drawn layers. Gaze.cs positions and animates the arms, eyes, cup, fan and feet at runtime. PortraitDrag.cs handles local grab and drop. The supplied art is already packaged and a build does not need the reference HTML or original portrait.

## Files

Scene.cs dispatches scene changes. Coast.cs and Habitat.cs draw terrain and ocean layers. Polar.cs, Garden.cs, Glass.cs and Gaze.cs implement the scene interactions. Shell.cs isolates the Windows Explorer integration. GlowLagoon.cs retains the original internal class name and implements the DeskAlive lifecycle. Ui.cs, Startup.cs and Updates.cs implement scene selection, opt-in sign-in and the manual release check.

The repository and author link live in Updates.cs. Publish stable versions as vMAJOR.MINOR.PATCH when ready. Update Releases.VersionText and app.manifest together. The assembly, settings, version check and HTTP user agent use VersionText.

## 0.9.1 checks and packaging

The revised build embeds two Vazirmatn instances (400 and 700) and the SIL Open Font License from models. Font registration is process-local. Controls.cs contains the visual palette, numeric and time inputs and choice controls. StudioTests checks paw connectivity by flood fill from a chest pixel in the rendered alpha mask at three scales and both orientations.

StudioTests runs with the other suites. It includes a signed HTTP response fixture, unsigned and malformed input, presets, schedules, monitor swaps, synthetic portrait previews, UI localization and a private PNG. Pass an existing output directory to StudioTests.exe to render a square 10-second MP4 and UI images. No FFmpeg dependency is required by the application. Windows Media Foundation and an H.264 encoder are needed for MP4. The signing procedure is documented in [community](community/README.md).

The optional foreground test opens a temporary normal window, exercises the companion at accelerated time and checks that focus and hit testing stay on the underlying windows. Do not interact with other apps while it runs. Acceptance --live now also refreshes the Explorer desktop twice and checks that the patch objects survive.

    . .\build.ps1 -Test
    & $compiler @appFlags /main:PetTest /out:PetTest.exe PetTest.cs @runtime @scene @assets
    .\PetTest.exe
    & $compiler /nologo /unsafe /optimize+ /platform:x64 /out:SceneBench.exe SceneBench.cs @scene @assets
    .\SceneBench.exe 25 balanced

Build the per-user MSI with WiX Toolset 5.0.2. Its inputs are DeskAlive.exe, lagoon.ico and the two plain text guides. Produce the portable package separately.

    wix build DeskAlive.wxs -arch x64 -o DeskAlive-0.9.1-win-x64.msi -pdbtype none
    Compress-Archive -LiteralPath DeskAlive.exe,Readme-en.txt,Readme-fa.txt -DestinationPath DeskAlive-0.9.1-win-x64.zip

Only publish after the review build has been approved. Update readme download destinations together with the actual release assets.
