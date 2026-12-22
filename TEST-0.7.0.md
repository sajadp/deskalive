# DeskAlive 0.7.0 verification

## Windows 11 x64

- Built the final portable EXE with the .NET Framework x64 compiler using `.\build.ps1 -Test`. Scene tests, smoke tests, OptionsTest, DisplayTest, WorldTests and RevisionTests completed. The last three printed 51, 131 and 21 successful checks respectively.
- Ran `Acceptance.exe --live` with a temporary profile on one 3440 × 1440 monitor. Tested the ten cards, glass image adjustments, language switch, energy controls, Explorer attachment, full-size layered child, switching all ten scenes, pause, resume and clean deactivation. The harness isolates settings and does not test the real sign-in shortcut or weekly service.
- Ran EdgeProbe with an off-screen native window. Moving its frame reduced accumulated depth from approximately 3.50 to 0.35 and produced 82 grains with a spill region. WorldTests exercised plowing, wind, density, ledge changes and stacking.
- Checked Windows endpoint meter availability on this PC. Used synthetic audio to check pulse attack, decay and rear curtain brightness. The app preserves the off setting after restart. Inactive devices can report silence.
- Tested seasonal scenes and day/night follower counts and movement. The sun follows approximate local daylight in the northern hemisphere without a location lookup.
- Simulated horizontal and stacked displays, negative coordinates, lighthouse positioning, independent profiles and transient empty and partial desktop icon snapshots.
- Verified the built-in wallpaper list, absence of the online catalog and key-entry workflow from the release build, and the local package contents.

Windows 10, two physical displays, hot-plug, the real dual-display confirmation dialog, manual Explorer refresh and sustained music or microphone response remain unverified on this build. The portable binary is unsigned.

## Scene benchmark

![CPU and memory measurements](media/performance-070.svg)

Measurements from one Windows 11 PC with 24 logical processors. Each row compares two fresh x64 processes running the same 1920 × 1080 scene offscreen with a moving pointer. The engine uses a fixed spring noon, 40 warm-up ticks, 120 measured updates and a target interval of 50 ms. Snowfall includes two ledges. Northern Lights receives synthetic input. The rug's separate overlay and the glass photo workflow are excluded.

| Scene | Balanced CPU | Eco CPU | Balanced MiB | Eco MiB | Balanced s | Eco s |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Northern Lights | 4.120% | 3.284% | 50.25 | 50.25 | 9.47 | 6.01 |
| Kitten & Yarn | 0.726% | 0.434% | 57.04 | 56.84 | 6.01 | 6.00 |
| Firefly Garden | 0.347% | 0.260% | 56.56 | 56.31 | 6.00 | 6.02 |
| Snow Puff | 0.347% | 0.293% | 48.42 | 48.18 | 6.00 | 6.01 |
| Polar Light | 0.303% | 0.401% | 51.80 | 51.74 | 6.01 | 6.01 |
| Snowfall | 0.303% | 0.271% | 54.41 | 54.56 | 6.01 | 6.00 |
| Glow Lagoon | 0.173% | 0.108% | 50.36 | 50.17 | 6.01 | 6.01 |

CPU is total process CPU time divided by elapsed time and logical processor count. RAM is the mean process working set sampled every ten ticks. The chart rounds values. These are single runs of the renderer, excluding the Windows desktop layer, live audio hardware and the settings window. They do not predict battery life, total application memory or frame rate on another machine.

Northern Lights in Balanced needed 9.47 seconds for the six-second workload. Its 4.12% share of this 24-thread machine is close to one fully occupied logical processor. Polar Light used slightly more CPU in Eco in this sample. The live application adapts its update interval to load.

### Reproduce in PowerShell

From the source directory on Windows x64 with .NET Framework 4.8, run the following commands.

```powershell
. .\build.ps1
& $compiler /nologo /unsafe /platform:x64 /optimize+ /out:SceneBench.exe SceneBench.cs @scene @assets
foreach ($id in 25, 21, 13, 16, 22, 23, 0) {
    .\SceneBench.exe $id balanced
    .\SceneBench.exe $id eco
}
```

Each output line contains scene ID, mode, CPU percent, mean working set in MiB, elapsed seconds and logical processors. [Build and acceptance instructions](BUILD.md).
