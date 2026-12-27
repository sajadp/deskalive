# Windows 0.9.0 release checks

The x64 build ran the full `build.ps1 -Test` suite in an isolated checkout with temporary settings. All suites passed after updating the gallery count and adding coverage for the new tile.

- All 11 gallery entries, both human portraits and four Desk Pals rendered offscreen. Sizes included 800 × 600, 1200 × 1200, 1080 × 1920, 3840 × 1080, 3440 × 1440 and 3840 × 2160. Checks cover first paint, bounded updates, blink, rest, movement, placement, click-through margins and drag transactions. The bear stays pinned. Simulated two-, three- and four-monitor spans bound the animation to the primary screen.
- Cursor pets passed 2,100 raw poses and 2,100 rendered frames. The largest stray component in the raw-pose check was zero pixels. Interaction tests include left and right clicks, scrolling both ways, drag, typing and return, menu avoidance, negative coordinates and DPI changes. 30/60/120 Hz are simulated input rates.
- Monitor tests simulated independent display preferences, role changes, legacy profile migration and the 96 MiB span limit. There was no physical multi-monitor or battery endurance test in this pass.
- The offline Snowfall fixture sampled these active particle counts. These are simulation results, not CPU or RAM benchmarks.

| Mode | At rest after 6 s | After movement | Auto plow passes over 84 simulated seconds |
|---|---:|---:|---:|
| Balanced | 71 | 71 | 2 |
| Quiet hours | 15 | 24 | 2 |
| CPU guard | 8 | 24 | 2 |
| Manual Eco | 0 | 24 | 0 |
| Battery Eco | 0 | 24 | Not sampled |

A separate local input check sent synthetic down, move and up messages to a hidden test child window. Each draggable character committed one position. A separate regression test grabbed each one mid-stride and checked that a drop landed within a pixel of the requested offset. Cancelling preserved the prior placement. The bear committed none. The settings test also reloaded all three saved positions. No input was sent to Explorer.

The portable ZIP was extracted and its three files matched the build. The MSI was packaged for per-user installation. No installation or desktop activation was performed on the user's machine. See [the Mac test run](https://github.com/sajadp/deskalive/actions/workflows/macos.yml?query=branch%3Amacos%2F0.1.2) for the separate 0.1.2 preview.
