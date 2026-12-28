# Windows 0.9.2 local verification

Built in an isolated worktree based on `cb4b67d` using the .NET Framework x64 compiler. The test host ran Windows 10 build 19045 with a single 1920 × 1080 display at 96 DPI. No active wallpaper or personal settings were used.

## Regressions

`.\build.ps1 -Test` completed all ten suites, including the new `MotionTests`.

- SceneTests and Smoke exercise the scenes at multiple canvas sizes. DisplayTest covers independent DPI, signed coordinates, monitor removal and spanning limits with synthetic displays.
- MotionTests sends WM_PRINT and WM_PRINTCLIENT to a hidden Layer at two scales and checks sampled pixels. It also checks the four portrait compositions against their GDI+ reference, pose continuity across clock changes, pupil limits, playback after pointer idle, garden direction changes and migration of saved selections.
- WorldTests exercises the ten gallery entries and the calendar controls. It switches from automatic to summer, cycles to autumn and reloads the setting. Former Snowfall entries map to Glow Lagoon without shifting other scene IDs.
- CursorTests exercises eight species at 30, 60 and 120 simulated updates per second. It checks 2,400 raw poses, 2,400 outlined frames, 2,960 fall frames and 960 poses of the ledge kitten, including wall contact, hearts, play and sleep.
- OptionsTest uses release fixtures to check installed versus portable selection, tag matching, untrusted download URLs and missing assets. A live 0.9.2 release was not used.

A separate 1080p offscreen run exercised 300 ticks per portrait with pointer motion, taps, idle, simulated clock changes, Eco transitions and repositioning the three draggable characters. All 1,200 presented frames had visible foreground samples inside the grip. Sampled output agreed with the scene buffer, including 56 forced shell repaints.

## Timing

The existing `SceneBench.cs` ran in a separate process per row and build, Balanced, 1920 × 1080, 40 warmup ticks and 120 timed ticks paced at 50 ms. CPU is process time divided by elapsed time and six logical processors. Memory is mean working set across twelve samples. Input and sound level were synthetic.

| Scene | CPU 0.9.1 | CPU 0.9.2 | MiB 0.9.1 | MiB 0.9.2 |
| --- | ---: | ---: | ---: | ---: |
| Bear | 8.022% | 2.728% | 62.37 | 61.81 |
| Firefly Garden | 2.428% | 1.215% | 53.70 | 53.16 |
| Northern Lights | 9.915% | 4.465% | 47.65 | 46.26 |

A separate offscreen 3840 × 2160 probe measured elapsed milliseconds per rendered update in Scene.Tick with synthetic pointer motion and varying music level. Each process warmed up for 10 ticks after the initial frame and ran 80 unpaced ticks with a simulated interval of 34 ms.

| Scene | 0.9.1 ms | 0.9.2 ms | Rendered ticks, old / new |
| --- | ---: | ---: | ---: |
| Bear | 88.24 | 18.96 | 80 / 80 |
| Capybara | 68.67 | 16.57 | 80 / 80 |
| Chick | 58.55 | 16.54 | 80 / 80 |
| Coffee cat | 52.67 | 16.31 | 80 / 80 |
| Northern Lights | 80.68 | 22.75 | 40 / 80 |
| Firefly Garden | 15.10 | 10.23 | 40 / 80 |

These short local runs exclude Explorer presentation, audio endpoint latency and driver overhead. Garden and Northern Lights can now render more frames during activity. CPU at an uncapped rate can differ from the paced comparison. The aurora field and distant garden backdrop use bounded internal resolutions.

## Packaging and limits

A Windows Installer trial used private per-user packages without shortcuts, with a unique installation directory, registry key, component ID and upgrade family. It installed 0.9.1, upgraded directly to 0.9.2 and removed the fixture. The Windows Installer API found exactly one registered version after each install and none after cleanup. Executable versions and SHA-256 matched both builds. The output MSI retained the production upgrade family and used a new ProductCode. The executable and both guides matched the extracted ZIP.

The exact error on the user's existing installation was not reproduced. The production MSI was inspected without installing it. A physical Win+Tab desktop switch, live playback latency, battery life, Windows 11, other GPUs and physical multi-monitor systems remain unverified in this run.
