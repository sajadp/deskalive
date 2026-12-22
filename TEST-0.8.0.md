# DeskAlive 0.8.0 | Local verification

The final build passed the white/purple default and dark/teal toggle checks, both languages, persistence after reopening and live Explorer checks. New coverage tests lenj placement after regrouping folders, swimmer counts, drawing limits, wave decay and sound response. Comparing two synchronized aurora renderers with and without a synthetic beat showed only non-decreasing sampled RGB channels during the attack and matching frame checksums after release.

The kitten now shares the torso's transform with all four joints. A pixel-connectivity test starts from the chest on the alpha mask and searches for a path to each paw within two pixels. It passed 528 frames for each of 152, 256 and 340 px sprites in both directions (3,168 frames and 12,672 paw checks). The test also checks that a planted paw stays stationary through support. Physical appearance beyond the tested poses is a visual judgment.

Studio now accepts direct localized numeric input and typed daily start times. Tests cover Persian and Arabic digits, invalid ranges, negative values, selection from the popup and both UI languages. The font resources are embedded and loaded in process only.

Development started from main at c4840da.

## Host and scope

Windows 11, one physical 3440 × 1440 display, 24 logical processors. x64 .NET Framework build, version 0.8.0.0. The automated suite uses temporary profiles and synthetic files. Live acceptance activates the Explorer layer temporarily, suppresses remote usage delivery and deactivates the layer on completion. No desktop screenshots or personal folder names are included.

| Check | Result |
|---|---|
| build.ps1 -Test | Passed SceneTests, Smoke, OptionsTest, DisplayTest, WorldTests, RevisionTests and StudioTests. 627 successful log lines including repeated checks across sizes and configurations. |
| Acceptance.exe --live | 63 affirmative checks including all 11 tiles, live scene switching, explicit Explorer refresh, pause, resume and deactivation. |
| Explorer | The same island objects were retained across eight samples after each Explorer Refresh in Polar Light and Glow Lagoon. Explorer process restart was not forced. |
| Displays | Synthetic mixed DPI, negative origins, vertical span, role changes, pinning, reattachment, independent settings and simulated resource limits passed. |
| Kitten | A real foreground test window remained active through 168 accelerated updates. Its left edge moved during the run. The overlay stayed visible, the sampled hit test passed through, and its vertical range exceeded 30% of the display height. Separate pose tests check both edges, ledge and rest. |
| EdgeProbe | A moving native test window shed 82 grains on this run. |
| Studio | Persian and English tabs rendered. Checked midnight wrap, exact boundaries, manual override and changes to the secondary display. |
| Gallery | Bundled signature verified, tampering and older revisions rejected, damaged cache recovered, HTTP fixture update and failure preservation passed. Three first-party looks passed the local reviewer. The suite uses a local feed fixture. |
| Export | All 11 portrait scenes rendered. PNG output, preservation of an existing file on cancellation, and 3 MP4 shapes passed. |
| Installer | WiX 5.0.2 built a per-user MSI. Windows Installer administrative extraction returned 0. The app and both guides matched SHA-256 hashes of the inputs. |

## Rebuild checks

- The layout checks now exercise all 11 tiles in both languages and both appearance settings on the main screen. They reject overlapping visible controls. The main kitten switch is tested across a restart.
- Two seeded kitten sequences cover 5,200 steps with and without a suitable window. Both directions exercised all six activities. The test rejects consecutive repeats and checks four paws in an additional 1,040 rendered frames.
- In the 3440 × 1440 test with 60 sample icons, one added or moved icon originally triggered 13 terrain passes at 33 ms steps. The revised path bakes the terrain once and blends only the changed patches over 240 ms. Measured frame work on this host took 40–83 ms on the first update, then approximately 4–6 ms during the reveal. This is offscreen render time. Explorer polling and display latency are separate.
- FFmpeg decoded each 1280 × 720 clip end to end. Twelve silent scene videos run for eight seconds each, and the original window kitten study runs for 22 seconds.

## Scene benchmark

These CPU and memory figures precede the interface and island rebuild.

Same 120 updates at 50 ms as the 0.7.0 SceneBench test, 40 warm-up ticks, 1920 × 1080 offscreen, simulated audio and moving pointer. Each mode is measured in a separate process. CPU is a percentage of all 24 logical processors. Values are individual observations. Elapsed time includes the pacing delay. It does not measure the interactive window's frame rate.

| Version / theme | Mode | CPU % | Working set MiB | Seconds |
|---|---|---:|---:|---:|
| 0.7.0 Northern Lights | Balanced | 4.124 | 50.24 | 9.44 |
| 0.7.0 Northern Lights | Eco | 3.197 | 50.28 | 6.01 |
| 0.8.0 Northern Lights | Balanced | 1.149 | 50.49 | 6.01 |
| 0.8.0 Northern Lights | Eco | 0.585 | 50.44 | 6.01 |
| 0.8.0 Persian Gulf | Balanced | 0.141 | 51.85 | 6.01 |
| 0.8.0 Persian Gulf | Eco | 0.239 | 51.53 | 6.00 |
| 0.8.0 Glow Lagoon | Balanced | 0.206 | 54.04 | 6.01 |
| 0.8.0 Glow Lagoon | Eco | 0.087 | 51.61 | 6.02 |

The final run overlapped other build work. The very low Gulf readings have an inverted order, so they do not establish an Eco saving. Results on other hardware and live desktops can differ.

## Video verification

The final build rendered and decoded the 10-second 1080 × 1080 Gulf clip again, with 240 frames. Earlier in the 0.8.0 cycle, Windows Media Foundation rendered silent H.264. FFprobe and full FFmpeg decode passed for 1080 × 1080 at 10 seconds (240 frames), 1080 × 1920 at 15 seconds (360 frames), and 1920 × 1080 at 30 seconds (720 frames). A separate 22-second simulated window motion study uses the same kitten poses.

## Open verification

Windows 10, physical dual displays, hot-plug and dock changes, long-running audio/microphone interaction, auto-hidden or side taskbars, real MSI installation, upgrade and uninstall still need independent verification. Neither the EXE nor the MSI has Authenticode signing. Only the preset catalog is signed. To avoid leaving an installation on the user's computer, this test extracted the MSI into a temporary directory.
