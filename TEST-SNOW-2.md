# Snowfall stops on an idle desktop — issue 2

The [report and follow-up](https://github.com/sajadp/deskalive/issues/2) identify v0.8.1, Balanced, AC power and immediate recovery on pointer motion. They do not include quiet-hours settings or load samples. Both paths below reproduced the symptom independently. No evidence identifies which one was active on the reporter's computer.

## Reproduction on Windows x64

The published v0.8.1 tag resolved to 27dcfeb. Windows C# files and build.ps1 matched the candidate's starting point 1a14ac0. The comparison uses a temporary profile, a synthetic 1920 × 1080 display at 96 DPI, a simulated taskbar and one window edge. SnowTests calls ApplyPower, RefreshWorld, Governor.Update, ApplyWorld, DisplaySurface.Draw and Scene.Tick. Input samples are controlled. It does not activate a wallpaper, transmit reports, play audio or open user profiles.

The pointer stays at (800, 510) for six simulated seconds in 50 ms steps and then moves one pixel. Snow density is 60. The table shows active flakes, independent of how many happen to be clipped by an edge.

| Selected mode and input | Tag at 3.95 / 4.2 / 6 s | Candidate at 3.95 / 4.2 / 6 s | First moved frame, both |
|---|---|---|---|
| Balanced, AC, no reduction | 71 / 71 / 71 | 71 / 71 / 71 | 71 |
| Balanced, AC, focus enabled at noon inside 09–17 | 24 / 0 / 0 | 24 / 23 / 15 | 24 |
| Balanced, AC, two 4% CPU samples against 3% | 24 / 0 / 0 | 24 / 21 / 8 | 24 |
| Manual Eco on AC | 24 / 0 / 0 | 24 / 0 / 0 | 24 |
| Auto on battery | 24 / 0 / 0 | 24 / 0 / 0 | 24 |

In the tag, Adaptive.cs sets Throttle from low, workHours or loadGuard.Limited. A manual Balanced choice clears only low. The scene and display draw path both set Eco from the combined flag. Snow.Step resets rest when the local pointer changes. While stationary, the Eco branch stops flakes after four seconds. Scene.Tick also skips resting Eco scenes after five seconds when there are no other pending effects. The automatic plow countdown only advances outside Eco. Removing just the four-second cutoff would leave the early exit and the plow problem.

A memory target breach or system memory load of at least 88% immediately limits detail. CPU pressure requires two hot samples. Production sampling is at two-second intervals. The guard keeps its reason during recovery. Critical memory pressure disables effects even when the pointer moves. Windows Battery Saver pauses rendering. A covered desktop takes a separate rest path.

## Changes and checks

* Keep the global timing, detail guard and critical suppression decisions separate from permission to sleep. Only manual Eco and automatic battery Eco sleep the snow scene. In focus and guarded Balanced, thin the flakes over a second and restore the active budget on the first moved frame. Leave Eco's four-second behavior intact. Use a 50 ms idle target for exposed unrestricted snow instead of 66 ms. The dynamic frame-cost limiter still applies.
* Show the effective mode in the settings heading and the tray tooltip in both languages. Guarded mode distinguishes app memory, system memory and CPU. The selected button still represents the stored preference.
* Give flakes eased wind response and varied fall rates. Distribute landings over neighboring bins. Shade just the saved drift strips. Keep the existing scratch and particle bounds.
* After about 12 seconds of eligible animation and sufficient snow at the floor, sweep from right to left. Wait 42–64 seconds after the pass before checking again. Pauses, hidden surfaces, critical suppression and Eco do not advance the automatic countdown. The manual button remains available in Eco.
* The new suite checks frame pixels away from the ledges, render counts, motion recovery, changing modes without moving the pointer, both UI languages, guard recovery and repeated automatic plowing. At 800 × 450 each of the three Balanced cases completed two starts in 84 simulated seconds. Eco had no automatic pass and the manual pass worked. Existing WorldTests cover window shake, brush, pickup, snowman, wind, reaccumulation, light changes and exact frame restoration.

## Offscreen measurements

Windows 10 build 19045, x64, six logical processors. Two trials per version in alternating order. CPU is the mean of the two per-process percentages. WS and private memory are the largest sampled values in MiB. See [all 32 rows](measurements/snow-issue-2.csv).

| Mode | Phase | Tag CPU % | Fix CPU % | Tag WS | Fix WS | Tag private | Fix private |
|---|---|---:|---:|---:|---:|---:|---:|
| balanced | idle | 0.933 | 0.702 | 77.89 | 76.98 | 68.95 | 68.73 |
| balanced | moving | 1.398 | 0.754 | 79.12 | 78.18 | 70.11 | 69.84 |
| focus | idle | 0.077 | 0.052 | 78.04 | 77.13 | 69.23 | 68.71 |
| focus | moving | 0.807 | 0.390 | 79.17 | 78.28 | 70.30 | 69.73 |
| guard | idle | 0.077 | 0.206 | 77.87 | 77.32 | 69.20 | 68.84 |
| guard | moving | 0.754 | 0.234 | 79.02 | 78.47 | 70.27 | 69.91 |
| eco | idle | 0.077 | 0.077 | 77.98 | 77.31 | 69.29 | 69.09 |
| eco | moving | 1.197 | 0.624 | 79.20 | 78.52 | 70.42 | 70.16 |

All comparison thresholds passed. These short measurements show considerable timing noise. For example, the two candidate Balanced idle runs rendered 100 and 80 frames, with process CPU readings of 1.1972% and 0.2068%. Do not infer a guaranteed frame rate, speedup or battery saving. The guard now renders a small number of flakes instead of sleeping. In this sample that increased mean idle CPU by approximately 0.13 percentage points. Eco recorded zero idle renders in both versions.

## Repeat locally

Use separate trusted Windows checkouts with .NET Framework x64. Run from the candidate directory.

```powershell
.\build.ps1 -Test
.\Measure-Snow.ps1 -Baseline ..\SnowBaseline
```

The second command compiles the same probe against both sources and alternates their order. It writes the raw CSV to a unique test-snow directory. For each phase it checks renders, flakes and sample counts. The CPU allowance is 1.25 times baseline plus 5% of one logical core, normalized to the whole machine. Each sampled memory peak may increase by at most 8 MiB. These are regression thresholds for this workload, not guarantees on other PCs.

Each measurement process advances 5.55 simulated seconds before the timed idle phase. Idle and moving each last about five wall-clock seconds. The candidate's first plow may occur in the moving phase. The probe uses requested frame intervals and real process counters. It excludes Explorer attachment, shell edge discovery, desktop blitting and compositor costs. The workload is an offscreen render test, not a physical laptop, battery-life or live-desktop test.
