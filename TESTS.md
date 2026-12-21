# DeskAlive 0.3.1 • Local verification

Windows 11 x64 build 28000.3782, one 3440 × 1440 display, 100% scaling. The executable is unsigned.

- The 0.3.0 gallery opened, but Activate wallpaper returned to preview on this display. The old size check rejected it before attachment.
- Two temporary solid colors tested composition behind Explorer icons. For each color, the original child window matched 0 of 114 sampled points on an exposed horizontal line. The opaque layered child matched 109 of 114. Only points hit-testing to the icon list were counted. The tolerance was a summed RGB difference below 20. No desktop image was saved.
- The 0.3.1 acceptance test verified the gallery, English and Persian controls, a synthetic photo, native-size attachment, the layered style on the raised desktop, six scene switches, pause, resume and deactivation.
- All six scenes and both character variants rendered offscreen at 3440 × 1440 (100%) and 3840 × 2160 (150%). The tests covered full first frames and bounded updates. The Full HD pose comparison, lagoon tests at three scales, scene tests, display limits, version parsing and temporary shortcut tests passed.
- A physical 4K display, Windows 10 with this patch, sign-in, reboot, sleep, Explorer restart and long-duration performance were not retested. Multiple active monitors remain unsupported.

## Historical results for 0.3.0

Unsigned Windows x64 preview. Tests ran on Windows 10 Pro build 19045 with six logical processors.

## Build identification

The EXE file properties list Sajad Parvaneh as author and include the copyright notice. This is descriptive metadata. There is no Authenticode signature on this preview. The release includes the SHA-256 checksum of the portable ZIP.

## Checked

- An automated WinForms harness loaded the compiled assembly, selected all six cards, switched between single characters, tried both UI languages, Eco and Balanced, passed a local synthetic picture to the photo loader and exercised all five glass controls. Initial startup was off. No screenshot of a personal desktop was used.
- A separate temporary attachment test on Windows 10 created the native layer behind the icons and exercised theme changes, pause, resume and deactivation. The layer was disposed. No desktop icons were dragged. This checks the controls and layer lifetime, not visual inspection of every wallpaper on an uncovered desktop.
- The lagoon mask, hysteresis, separation and idle tests passed offscreen at 100%, 125% and 150%. The separate full HD pose check tested both characters at three views against sampled red channel values calculated from a 1:1 reference. Maximum sampled error was zero.
- Automated scene tests checked blinking, smiling after the pointer stops, relaxing after it moves, connected ice, penguin placement, identical dolphin coordinates for two different pointer directions, different beam angles, glass masking, tint and selection of the closest flower. Polar, garden and glass stopped and woke as expected in Eco. The lagoon has its own idle test. Blinks remain intentional during character idle. Balanced keeps slow polar motion.
- Shortcut creation, identity check, saving and reading settings, updating preferences and removal passed in a throwaway folder. No shortcut was registered for the actual user. Before publication, the live release request returned no public repo or release. Newer, equal and malformed version strings were tested locally.
- The optional developer video from Preview.cs is 960 × 540, 25 fps, 765 frames, 30.6 seconds. FFmpeg decoded it without errors. It illustrates the renderer, not a desktop recording.

- The 32-second launch film was encoded at 30 fps in Full HD and 720p. Both versions decoded to the end. The Windows desktop is staged with sample folders. Their animation is driven by scripted inputs to the scene renderer.

## Short renderer measurements

Balanced, 1920 × 1080, scripted motion for about ten seconds per row, run sequentially in one process. CPU is process time divided by elapsed time and six logical processors. Total working set is sampled about every half second, including shared pages. It is not private working set. Short run results vary with scheduling and order.

| Scene | CPU mean | Mean MiB | Peak sampled MiB | Frames updated |
|---|---:|---:|---:|---:|
| Firefly Garden | 1.348% | 52.95 | 53.84 | 215 |
| Snow Puff | 1.194% | 49.30 | 50.02 | 214 |
| Girl | 3.012% | 53.83 | 54.92 | 214 |
| Boy | 1.120% | 58.44 | 59.21 | 213 |
| Liquid Glass | 0.182% | 59.43 | 59.77 | 23 |
| Polar Light | 1.431% | 60.07 | 60.20 | 162 |
| Glow Lagoon | 1.195% | 60.26 | 60.34 | 212 |

The girl crossed the 3% interaction target by 0.012 percentage points in this run. Garden initially measured 5.867%. Caching the stem and firefly layers and compositing affected rows reduced the measured cost. Glass refreshes its highlight only near panes. The benchmark excludes loading and moving glass panels, desktop presentation, DWM, the settings UI, Explorer polling and GPU usage.

## Remaining checks before stable release

A clean Windows 10 machine, Windows 11, sign-out and sign-in with explicit opt-in, a full reboot, startup-disabled Windows policy, real sample-folder drags on an isolated desktop, multi-minute resource stability, 60-second baseline, idle, active and fullscreen GPU and DWM comparisons, battery use, sleep and Explorer recovery on this build, live high-DPI scaling, a real newer release and code signing. Multiple monitors and resolutions above Full HD are outside the current support envelope.
