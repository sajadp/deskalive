# DeskAlive for macOS · engineering preview

This branch targets macOS 13+ with Intel or Apple silicon. Automated tests use temporary settings with reporting disabled. The wallpaper's existing [weekly report](README.md#privacy-and-weekly-activity) does not include cursor or typing activity.

## Northern Lights and Window kitten

[Intel build and tests](https://github.com/sajadp/deskalive/actions/runs/52378608146/job/162013310364) · [Apple silicon verification](https://github.com/sajadp/deskalive/actions/runs/52385901407)

Intel and Apple silicon runners tested the same ZIP. The Intel build verified both architecture slices and the ad hoc signature. The hosted checks do not request audio or screen capture permissions. Self-test feeds three synthetic tones followed by silence, checks curtain brightness and drives the kitten along both sides of a sample window.

For manual verification, start with sound off. Select Mac audio and grant system permission if prompted. Reopen the app if required. Play and pause a track, then try the microphone with playback paused. Watch each meter and check that sound stops when all Northern Lights surfaces are hidden. Activate Window kitten with a regular window, leave space at its sides and above it, move the window and switch Spaces.

## Cursor companion preview

Use the [0.1.4 preview ZIP](https://github.com/sajadp/deskalive/releases/tag/macos-v0.1.4-preview.1). For 0.1.4, try a short click and a reversing drag with the duck and chicken. The bill touches the ground on a click and holds the grab point during a drag. Check right-click, fast motion, two quick clicks and a circle in both directions. Click the coffee cat and then drag it to verify that only the click spills coffee. Open **Cursor pet** in Studio or the menu bar, try a click, drag, scroll or typing preview, then switch on **Show across apps** and choose **Save and activate**. The companion defaults to off and works with the wallpaper turned off. Typing reactions use elapsed time since key activity. The app does not read key codes or text.

The native rig test checks seven species at 30, 60 and 120 simulated steps per second. These rates are test inputs. Self-test renders Core Graphics poses and writes a contact sheet. Smoke-test opens the English and Persian settings panels, checks the click-through overlay and samples a synthetic cursor on a hosted Mac. The CSV separates timer ticks, image drawings and window moves. Each stage has 0.7 seconds of warm-up and a three-second sample. Idle, motion and Eco use the same presentation code as the overlay. Sampling excludes global input monitoring, display discovery, other apps and WindowServer. Off stages have no pet panel.

On a physical Mac, check click-through and focus while rapidly switching apps, trackpad scrolling in both directions, Control-click menus, drags across the Dock and external displays, typing and resuming mouse control. Test Reduce Motion, low power, sleep, wake and long idle periods. Confirm that disabling the pet leaves the wallpaper unchanged.

## Snowfall and Desk Pals

The Apple renderer advances a bounded snowbank in design points, using elapsed time for the plow and wind. Snow stays inside the wallpaper. Tests cover two automatic passes at slow and fast cadences, wind reversal, clearing the bank and a mid-pass snapshot. The gallery groups four portraits under ID 13. The bear stays pinned. The other three use bounded coordinates per character and display. The precomputed layers ship in models/13.bin, 14.bin, 15.bin and 17.bin. The smoke test calls the AppKit drag handlers with synthetic positions during a step, changes the timer from 8 to 30 to 12 fps, checks the landing and verifies a pause cancels an unfinished gesture. On a physical Mac, test a drag from the body, a click and a drag from outside the body. Confirm the position survives switching scenes and restarting.

## Reproduce

A push containing changes to macOS/ or the dedicated workflow on macos/0.1.4 or macos/preview starts a standard Windows runner for artwork only. It compiles the original local drawing routines and exports a small set of textures. On a Windows machine the equivalent is to run macOS/Artwork.ps1 from the repository root and transfer mac-art to the same location in a Mac checkout. No user desktop or local user photo is read by the generator.

Run `bash macOS/build.sh` in a checkout with mac-art and Xcode command-line tools. This builds two native architectures with Swift 5 language mode and combines the slices. The standard Intel runner builds the Universal 2 archive and exercises its Intel slice, including an unpacked test. A standard Apple silicon runner downloads that exact ZIP, verifies its checksum and signature, then tests its arm64 slice. If a hosted Mac is unavailable, the individual build and native test jobs show their own results. Check the individual jobs linked above for the published archive. Unzip the outer Actions download, verify with `shasum -a 256 -c SHA256SUMS.txt`, then expand the inner ZIP with Archive Utility. The build uses a local ad hoc signature for testing. It has no Developer ID or notarization. Gatekeeper may block a downloaded build. Keep macOS security protections enabled. Build locally for development or use a notarized build for distribution.

The preview lives in the menu bar. Closing Studio hides settings. Click the menu bar icon to reopen, pause, deactivate or quit. Activation is explicit. If enabled, login registration is handled by the OS. Presets are small local JSON files for the Mac preview only. They exclude photo paths and login settings.

## Scope

Eleven scene choices use native layer animation, including a bear portrait supplied with permission. Milo and Miro share a tile. Move the pointer for gaze, ripples, the beacon and lights. Stroke the kitten or toss yarn. Move the rug in the preview and hover to fold. Pick a local photo for glass or rug. The desktop stays below Finder icons and passes through clicks. The ice, island and default glass layouts are illustrative. For islands choose Align with Finder to request a one-time layout snapshot. macOS may ask to allow Finder automation. The request returns only positions. Up to 80 positions per selected display stay in memory until a display change, reset or quit. Refresh after moving icons. CI uses synthetic coordinates only. Photo panels use a shared low-resolution texture for the frost. Snow and the plow are confined to the wallpaper. Window ledges, window kitten, desktop rug dragging, audio reactivity, full weather, a spanning canvas, gallery sync and movie export are outside this preview. Scheduled switching uses a day and night pair per display.

Artwork is shared through a cost-limited cache. The limit is a cache hint, not a RAM cap. Animation uses a bounded layer count and per-window timers. Covered windows, sleep, manual pause and critical thermals stop animation. Battery, low power, reduced motion, idle and multi-display policies bound frame cadence. A policy test is not a measurement.

## Hardware checks before release

On Actions runners only, the smoke test creates click-through windows in the ephemeral desktop and checks their frames and teardown. It then collects five-second preview samples for Aurora in four states. The CSV records updates, one-core process CPU and ending resident memory. The pointer path is synthetic. WindowServer and energy are excluded. The live desktop remains inactive during sampling. CPU and memory results are specific to that runner.

Verify Finder icon drag, Mission Control, Spaces, Stage Manager, full-screen apps, sleep, reconnect, Retina and mixed scale external displays. Test local photos and launch at login from Applications. Compare the same wallpaper for five minutes each with the desktop idle, pointer active, fully covered and on battery against the system wallpaper. Use Activity Monitor and Instruments to capture process CPU, memory, energy impact and WindowServer cost. Record the Mac model, monitor count, scale and OS. Do not extrapolate from a VM or a screenshot.
